using System.Text.Json;
using Npgsql;
using RabbitMQ.Client;
using Shop.Messaging;

internal sealed class OrderWorkflow(NpgsqlDataSource orders, IConfiguration config, ILogger<OrderWorkflow> log)
    : MessageWorker(config, log, Broker.OrdersQueue)
{
    protected override async Task Handle(IChannel channel, ShopEvent message, CancellationToken ct)
    {
        await using var connection = await orders.OpenConnectionAsync(ct);
        if (message.Topic == Broker.CheckoutTopic) await WaitForGracePeriod(connection, message.OrderId, ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        WorkflowOrder order;
        await using (var select = CheckoutStorage.Command(connection, tx, """
            SELECT owner,basket_version,status,decline,lines::text FROM shop_orders WHERE id=$1 FOR UPDATE
            """, message.OrderId))
        await using (var row = await select.ExecuteReaderAsync(ct))
        {
            if (!await row.ReadAsync(ct)) return;
            var lines = JsonSerializer.Deserialize<OrderLine[]>(row.GetString(4), CheckoutStorage.Json)!;
            order = new(row.GetString(0), row.GetString(1), Enum.Parse<OrderStatus>(row.GetString(2)),
                row.GetBoolean(3), lines.Select(line => new StockLine(line.ProductId, line.Quantity)).ToArray());
        }

        switch (message.Topic, order.Status)
        {
            case (Broker.CheckoutTopic, OrderStatus.Submitted):
                await CheckoutStorage.Move(connection, tx, message.OrderId, order.Status, OrderStatus.AwaitingValidation, null, ct);
                await Enqueue(connection, tx, message.Reply(Broker.StockRequestTopic, new StockRequest(order.Lines)), ct);
                break;
            case (Broker.StockResultTopic, OrderStatus.AwaitingValidation):
                var stock = message.Read<StockResult>();
                if (stock.Reserved)
                {
                    await CheckoutStorage.Move(connection, tx, message.OrderId, order.Status, OrderStatus.StockConfirmed, null, ct);
                    await Enqueue(connection, tx, message.Reply(Broker.PaymentRequestTopic, new PaymentRequest(order.Decline)), ct);
                }
                else
                {
                    await CheckoutStorage.Move(connection, tx, message.OrderId, order.Status, OrderStatus.Cancelled,
                        "A product no longer has enough stock.", ct);
                }
                break;
            case (Broker.PaymentResultTopic, OrderStatus.StockConfirmed):
                var payment = message.Read<PaymentResult>();
                var next = payment.Approved ? OrderStatus.Paid : OrderStatus.Cancelled;
                await CheckoutStorage.Move(connection, tx, message.OrderId, order.Status, next,
                    payment.Approved ? null : "The simulated payment was declined.", ct);
                await Enqueue(connection, tx, message.Reply(Broker.StockCompletionTopic, new StockCompletion(order.Lines, payment.Approved)), ct);
                if (payment.Approved)
                    await Enqueue(connection, tx, message.Reply(Broker.PaidTopic, new PaidOrder(order.Owner, order.BasketVersion)), ct);
                break;
        }
        await tx.CommitAsync(ct);
    }

    private async Task WaitForGracePeriod(NpgsqlConnection connection, Guid id, CancellationToken ct)
    {
        var grace = Math.Clamp(Configuration.GetValue<int>("OrderWorkflow:GraceSeconds"), 0, 45);
        if (grace == 0) return;
        await using var command = CheckoutStorage.Command(connection, null,
            "SELECT created_at FROM shop_orders WHERE id=$1 AND status='Submitted'", id);
        if (await command.ExecuteScalarAsync(ct) is DateTime created)
        {
            var remaining = created.AddSeconds(grace) - DateTime.UtcNow;
            if (remaining > TimeSpan.Zero) await Task.Delay(remaining, ct);
        }
    }

    private static async Task Enqueue(NpgsqlConnection connection, NpgsqlTransaction tx, ShopEvent message, CancellationToken ct)
    {
        await using var entry = CheckoutStorage.Command(connection, tx, """
            INSERT INTO shop_outbox(id,order_id,topic,trace_parent,payload)
            VALUES($1,$2,$3,NULLIF($4,''),$5::jsonb) ON CONFLICT DO NOTHING
            """, message.EventId, message.OrderId, message.Topic, message.TraceParent ?? "",
            message.Data?.GetRawText() ?? "null");
        await entry.ExecuteNonQueryAsync(ct);
    }

    private sealed record WorkflowOrder(string Owner, string BasketVersion, OrderStatus Status, bool Decline, StockLine[] Lines);
}
