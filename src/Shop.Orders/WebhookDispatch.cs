using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using RabbitMQ.Client;

internal sealed class WebhookDispatch(NpgsqlDataSource data, IConfiguration config, IHttpClientFactory clients,
    ILogger<WebhookDispatch> log) : BackgroundService
{
    private const string QueueName = "webhooks.paid";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await Broker.Factory(config).CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await Broker.Declare(channel, QueueName, Broker.PaidTopic, stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    var message = await channel.BasicGetAsync(QueueName, autoAck: false, stoppingToken);
                    if (message is null)
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(400), stoppingToken);
                        continue;
                    }
                    try
                    {
                        var paid = JsonSerializer.Deserialize<ShopEvent>(message.Body.Span, CheckoutStorage.Json)!;
                        var accepted = await Deliver(paid, stoppingToken);
                        if (accepted) await channel.BasicAckAsync(message.DeliveryTag, multiple: false, stoppingToken);
                        else await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                    }
                    catch (JsonException)
                    {
                        await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                    }
                    catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                    {
                        log.LogWarning("Local callback will retry after {ErrorType}.", error.GetType().Name);
                        await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: true, stoppingToken);
                        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    }
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Local callback worker will reconnect after {ErrorType}.", error.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    private async Task<bool> Deliver(ShopEvent paid, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var lookup = CheckoutStorage.Command(connection, null, """
            SELECT o.owner FROM shop_orders o JOIN shop_webhook_subscriptions s ON s.owner=o.owner
            WHERE o.id=$1 AND o.status IN ('Paid','Shipped')
            """, paid.OrderId);
        if (await lookup.ExecuteScalarAsync(ct) is not string owner || !Guid.TryParse(owner, out var identity)) return true;

        var body = JsonSerializer.SerializeToUtf8Bytes(new { id = paid.EventId, orderId = paid.OrderId, owner = identity, type = "order.paid" });
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        using var mac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256,
            Encoding.UTF8.GetBytes(config["Webhook:Secret"]!));
        mac.AppendData(Encoding.ASCII.GetBytes(timestamp + "."));
        mac.AppendData(body);
        using var content = new ByteArrayContent(body);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/callbacks/{identity}") { Content = content };
        request.Headers.Add("Webhook-Timestamp", timestamp);
        request.Headers.Add("Webhook-Signature", Convert.ToHexString(mac.GetHashAndReset()));
        using var receiver = clients.CreateClient("receiver");
        using var response = await receiver.SendAsync(request, ct);
        if ((int)response.StatusCode is 429 or >= 500) response.EnsureSuccessStatusCode();
        log.LogInformation("Callback for order {OrderId} returned {Status}.", paid.OrderId, (int)response.StatusCode);
        return response.IsSuccessStatusCode;
    }
}
