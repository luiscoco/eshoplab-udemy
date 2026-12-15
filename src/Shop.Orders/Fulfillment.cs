using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text.Json;
using Npgsql;
using RabbitMQ.Client;
using StackExchange.Redis;

internal sealed class Fulfillment(NpgsqlDataSource orders, CatalogInventory inventory, IConnectionMultiplexer cache,
    IConfiguration config, ILogger<Fulfillment> log) : BackgroundService
{
    internal const string Instrumentation = "eShopLab.Fulfillment";
    private static readonly ActivitySource Traces = new(Instrumentation);
    private static readonly Meter Meter = new(Instrumentation);
    private static readonly Counter<long> Outcomes = Meter.CreateCounter<long>("eshop.orders.outcomes");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await inventory.Initialize(stoppingToken);
                await using var broker = await Broker.Factory(config).CreateConnectionAsync(stoppingToken);
                await using var channel = await broker.CreateChannelAsync(cancellationToken: stoppingToken);
                await Broker.Declare(channel, Broker.CheckoutQueue, Broker.CheckoutTopic, stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    var message = await channel.BasicGetAsync(Broker.CheckoutQueue, autoAck: false, stoppingToken);
                    if (message is null)
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(350), stoppingToken);
                        continue;
                    }
                    try
                    {
                        var order = JsonSerializer.Deserialize<ShopEvent>(message.Body.Span, CheckoutStorage.Json)!;
                        await Complete(order, stoppingToken);
                        await channel.BasicAckAsync(message.DeliveryTag, multiple: false, stoppingToken);
                    }
                    catch (JsonException)
                    {
                        await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                    }
                    catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                    {
                        log.LogWarning("Fulfillment will retry after {ErrorType}.", error.GetType().Name);
                        await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: true, stoppingToken);
                        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    }
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Fulfillment will reconnect after {ErrorType}.", error.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    private async Task Complete(ShopEvent message, CancellationToken ct)
    {
        _ = ActivityContext.TryParse(message.TraceParent, null, out var parent);
        using var activity = Traces.StartActivity("orders.fulfill", ActivityKind.Consumer, parent);
        activity?.SetTag("order.id", message.OrderId);
        await using var connection = await orders.OpenConnectionAsync(ct);
        await WaitForGracePeriod(connection, message.OrderId, ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        string owner, version, status;
        bool decline;
        OrderLine[] lines;
        await using (var command = CheckoutStorage.Command(connection, tx, """
            SELECT owner,basket_version,status,decline,lines::text FROM shop_orders WHERE id=$1 FOR UPDATE
            """, message.OrderId))
        await using (var row = await command.ExecuteReaderAsync(ct))
        {
            if (!await row.ReadAsync(ct)) return;
            owner = row.GetString(0);
            version = row.GetString(1);
            status = row.GetString(2);
            decline = row.GetBoolean(3);
            lines = JsonSerializer.Deserialize<OrderLine[]>(row.GetString(4), CheckoutStorage.Json)!;
        }
        if (status == "Submitted")
        {
            await CheckoutStorage.Move(connection, tx, message.OrderId, OrderStatus.Submitted, OrderStatus.AwaitingValidation, null, ct);
            bool held;
            using (Traces.StartActivity("catalog.reserve_stock"))
                held = await inventory.Reserve(message.OrderId, lines, ct);
            var reason = held ? null : "A product no longer has enough stock.";
            if (held)
            {
                await CheckoutStorage.Move(connection, tx, message.OrderId, OrderStatus.AwaitingValidation, OrderStatus.StockConfirmed, null, ct);
                using var payment = Traces.StartActivity("payment.simulate");
                payment?.SetTag("payment.approved", !decline);
                await inventory.Finish(message.OrderId, lines, commit: !decline, ct);
                if (decline) reason = "The simulated payment was declined.";
            }
            var next = reason is null ? OrderStatus.Paid : OrderStatus.Cancelled;
            await CheckoutStorage.Move(connection, tx, message.OrderId,
                held ? OrderStatus.StockConfirmed : OrderStatus.AwaitingValidation, next, reason, ct);
            status = next.ToString();
            if (status == "Paid" && !string.IsNullOrEmpty(config["Webhook:Receiver"]))
            {
                await using var signal = CheckoutStorage.Command(connection, tx, """
                    INSERT INTO shop_outbox(id,order_id,topic,trace_parent) VALUES($1,$2,$3,NULLIF($4,''))
                    """, Guid.NewGuid(), message.OrderId, Broker.PaidTopic, activity?.Id ?? "");
                await signal.ExecuteNonQueryAsync(ct);
            }
            Outcomes.Add(1, new KeyValuePair<string, object?>("status", status));
        }
        await tx.CommitAsync(ct);
        if (status is "Paid" or "Shipped")
        {
            const string clear = "if redis.call('HGET', KEYS[1], 'version') == ARGV[1] then return redis.call('DEL',KEYS[1]) end return 0";
            await cache.GetDatabase().ScriptEvaluateAsync(clear, [$"basket:{owner}"], [version]);
        }
        log.LogInformation("Order {OrderId} is {Status}.", message.OrderId, status);
    }

    private async Task WaitForGracePeriod(NpgsqlConnection connection, Guid id, CancellationToken ct)
    {
        var grace = Math.Clamp(config.GetValue<int>("OrderWorkflow:GraceSeconds"), 0, 45);
        if (grace == 0) return;
        await using var command = CheckoutStorage.Command(connection, null,
            "SELECT created_at FROM shop_orders WHERE id=$1 AND status='Submitted'", id);
        if (await command.ExecuteScalarAsync(ct) is DateTime created)
        {
            var remaining = created.AddSeconds(grace) - DateTime.UtcNow;
            if (remaining > TimeSpan.Zero) await Task.Delay(remaining, ct);
        }
    }
}

internal sealed class CatalogInventory(IConfiguration cfg) : IAsyncDisposable
{
    private readonly NpgsqlDataSource db = NpgsqlDataSource.Create(cfg.GetConnectionString("catalogdb")!);

    public async Task Initialize(CancellationToken ct)
    {
        await using var command = db.CreateCommand("CREATE TABLE IF NOT EXISTS lab_reservations(order_id uuid PRIMARY KEY,state text NOT NULL)");
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> Reserve(Guid order, OrderLine[] items, CancellationToken ct)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        if (await State(connection, tx, order, ct) is not null) return true;
        foreach (var item in items.OrderBy(item => item.ProductId))
        {
            await using var hold = CheckoutStorage.Command(connection, tx, """
                UPDATE products SET available_quantity=available_quantity-$2 WHERE id=$1 AND available_quantity >= $2
                """, item.ProductId, item.Quantity);
            if (await hold.ExecuteNonQueryAsync(ct) == 0) return false;
        }
        await using var record = CheckoutStorage.Command(connection, tx,
            "INSERT INTO lab_reservations VALUES($1,'held')", order);
        await record.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task Finish(Guid order, OrderLine[] items, bool commit, CancellationToken ct)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        if (await State(connection, tx, order, ct) != "held") return;
        if (!commit)
        {
            foreach (var item in items.OrderBy(item => item.ProductId))
            {
                await using var release = CheckoutStorage.Command(connection, tx,
                    "UPDATE products SET available_quantity=available_quantity+$2 WHERE id=$1", item.ProductId, item.Quantity);
                await release.ExecuteNonQueryAsync(ct);
            }
        }
        await using var close = CheckoutStorage.Command(connection, tx,
            "UPDATE lab_reservations SET state=$2 WHERE order_id=$1", order, commit ? "committed" : "released");
        await close.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static async Task<string?> State(NpgsqlConnection connection, NpgsqlTransaction tx, Guid order, CancellationToken ct)
    {
        await using var command = CheckoutStorage.Command(connection, tx,
            "SELECT state FROM lab_reservations WHERE order_id=$1 FOR UPDATE", order);
        return await command.ExecuteScalarAsync(ct) as string;
    }

    public ValueTask DisposeAsync() => db.DisposeAsync();
}
