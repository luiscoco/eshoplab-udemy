using System.Text.Json;
using Npgsql;
using RabbitMQ.Client;

internal static class Broker
{
    public const string Exchange = "shop.events";
    public const string CheckoutQueue = "orders.fulfillment";
    public const string CheckoutTopic = "orders.submitted.v1";
    public const string PaidTopic = "orders.paid.v1";

    public static ConnectionFactory Factory(IConfiguration cfg) => new()
    {
        Uri = new Uri(cfg.GetConnectionString("event-broker")!),
        AutomaticRecoveryEnabled = false
    };

    public static async Task Declare(IChannel channel, string queue, string topic, CancellationToken ct)
    {
        const string dead = "shop.dead";
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(dead, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.QueueDeclareAsync(queue + ".dead", durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.QueueBindAsync(queue + ".dead", dead, topic, cancellationToken: ct);
        await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-queue-type"] = "quorum", ["x-delivery-limit"] = 4, ["x-dead-letter-exchange"] = dead },
            cancellationToken: ct);
        await channel.QueueBindAsync(queue, Exchange, topic, cancellationToken: ct);
    }
}

internal sealed record ShopEvent(Guid EventId, Guid OrderId, string Topic, string? TraceParent);

internal sealed class OutboxRelay(NpgsqlDataSource db, IConfiguration configuration, ILogger<OutboxRelay> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await Broker.Factory(configuration).CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), stoppingToken);
                await Broker.Declare(channel, Broker.CheckoutQueue, Broker.CheckoutTopic, stoppingToken);
                if (!string.IsNullOrEmpty(configuration["Webhook:Receiver"]))
                    await Broker.Declare(channel, "webhooks.paid", Broker.PaidTopic, stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    if (!await PublishOne(channel, stoppingToken))
                        await Task.Delay(TimeSpan.FromMilliseconds(400), stoppingToken);
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Outbox relay will retry after {ErrorType}.", error.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    private async Task<bool> PublishOne(IChannel channel, CancellationToken ct)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        ShopEvent pending;
        await using (var read = CheckoutStorage.Command(connection, tx, """
            SELECT id,order_id,topic,trace_parent FROM shop_outbox WHERE sent_at IS NULL
            ORDER BY created_at,id LIMIT 1 FOR UPDATE SKIP LOCKED
            """))
        await using (var row = await read.ExecuteReaderAsync(ct))
        {
            if (!await row.ReadAsync(ct)) return false;
            pending = new ShopEvent(row.GetGuid(0), row.GetGuid(1), row.GetString(2), row.IsDBNull(3) ? null : row.GetString(3));
        }
        var properties = new BasicProperties
        {
            Persistent = true, ContentType = "application/json", MessageId = pending.EventId.ToString(),
            CorrelationId = pending.OrderId.ToString()
        };
        await channel.BasicPublishAsync(Broker.Exchange, pending.Topic, mandatory: true, properties,
            JsonSerializer.SerializeToUtf8Bytes(pending, CheckoutStorage.Json), ct);
        await using var mark = CheckoutStorage.Command(connection, tx,
            "UPDATE shop_outbox SET sent_at=now() WHERE id=$1", pending.EventId);
        await mark.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        log.LogInformation("Published {EventType} for order {OrderId}.", pending.Topic, pending.OrderId);
        return true;
    }
}
