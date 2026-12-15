using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using RabbitMQ.Client;

using Shop.Messaging;

internal sealed class WebhookDispatch(NpgsqlDataSource data, IConfiguration config, IHttpClientFactory clients,
    ILogger<WebhookDispatch> log) : MessageWorker(config, log, Broker.WebhooksQueue)
{
    protected override async Task Handle(IChannel channel, ShopEvent paid, CancellationToken ct)
    {
        if (!await Deliver(paid, ct))
            throw new InvalidDataException("The configured webhook receiver rejected the callback.");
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
            Encoding.UTF8.GetBytes(Configuration["Webhook:Secret"]!));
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
