using System.Text.Json;
using Npgsql;
using Shop.Messaging;

internal sealed class OrderValidation(NpgsqlDataSource data)
{
    public async Task<bool> Claim(Guid? orderId, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        Guid id;
        StockLine[] lines;
        string? traceParent;
        await using (var claim = CheckoutStorage.Command(connection, transaction, """
            SELECT o.id,o.lines::text,
                (SELECT e.trace_parent FROM shop_outbox e WHERE e.order_id=o.id AND e.topic='orders.submitted.v1' LIMIT 1)
            FROM shop_orders o
            WHERE o.status='Submitted' AND o.validate_after<=now() AND ($1=$2 OR o.id=$1)
            ORDER BY o.validate_after,o.id LIMIT 1 FOR UPDATE OF o SKIP LOCKED
            """, orderId ?? Guid.Empty, Guid.Empty))
        await using (var row = await claim.ExecuteReaderAsync(ct))
        {
            if (!await row.ReadAsync(ct)) return false;
            id = row.GetGuid(0);
            lines = JsonSerializer.Deserialize<OrderLine[]>(row.GetString(1), CheckoutStorage.Json)!
                .Select(line => new StockLine(line.ProductId, line.Quantity)).ToArray();
            traceParent = row.IsDBNull(2) ? null : row.GetString(2);
        }
        await CheckoutStorage.Move(connection, transaction, id, OrderStatus.Submitted, OrderStatus.AwaitingValidation, null, ct);
        var message = new ShopEvent(Guid.NewGuid(), id, Broker.StockRequestTopic, traceParent,
            JsonSerializer.SerializeToElement(new StockRequest(lines), Broker.Json));
        await OrderWorkflow.Enqueue(connection, transaction, message, ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}

internal sealed class OrderValidationScheduler(OrderValidation validation, ILogger<OrderValidationScheduler> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var clock = new PeriodicTimer(TimeSpan.FromMilliseconds(500));
        while (await clock.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                for (var batch = 0; batch < 24 && await validation.Claim(null, stoppingToken); batch++)
                {
                    // Bound each scan so the service remains responsive on shutdown.
                }
            }
            catch (NpgsqlException error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Order validation will retry after {ErrorType}.", error.GetType().Name);
            }
        }
    }
}
