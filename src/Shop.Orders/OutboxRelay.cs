using System.Text.Json;
using Npgsql;
using RabbitMQ.Client;
using Shop.Messaging;

internal sealed class OutboxRelay(NpgsqlDataSource data, IConfiguration configuration, ILogger<OutboxRelay> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await Broker.Factory(configuration).CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), stoppingToken);
                await Broker.DeclareTopology(channel, stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    if (!await PublishOne(channel, stoppingToken))
                        await Task.Delay(TimeSpan.FromMilliseconds(300), stoppingToken);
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
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        ShopEvent message;
        await using (var read = CheckoutStorage.Command(connection, tx, """
            SELECT e.id,e.order_id,e.topic,e.trace_parent,e.payload::text,o.owner,o.basket_version
            FROM shop_outbox e JOIN shop_orders o ON o.id=e.order_id
            WHERE e.sent_at IS NULL
            ORDER BY e.created_at,e.id LIMIT 1 FOR UPDATE OF e SKIP LOCKED
            """))
        await using (var row = await read.ExecuteReaderAsync(ct))
        {
            if (!await row.ReadAsync(ct)) return false;
            var topic = row.GetString(2);
            var payload = row.IsDBNull(4) || row.GetString(4) == "null"
                ? (JsonElement?)null : JsonSerializer.Deserialize<JsonElement>(row.GetString(4));
            if (topic == Broker.PaidTopic && payload is null)
                payload = JsonSerializer.SerializeToElement(new PaidOrder(row.GetString(5), row.GetString(6)), Broker.Json);
            message = new(row.GetGuid(0), row.GetGuid(1), topic, row.IsDBNull(3) ? null : row.GetString(3), payload);
        }
        await Broker.Publish(channel, message, ct);
        await using var mark = CheckoutStorage.Command(connection, tx, "UPDATE shop_outbox SET sent_at=now() WHERE id=$1", message.EventId);
        await mark.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        log.LogInformation("Published {EventType} for order {OrderId}.", message.Topic, message.OrderId);
        return true;
    }
}
