using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using Shop.Messaging;

namespace Shop.Webhooks;

internal sealed class DeliveryWorker(WebhookStore store, IConfiguration configuration, IHttpClientFactory clients,
    ILogger<DeliveryWorker> log) : MessageWorker(configuration, log, Broker.WebhooksQueue)
{
    protected override async Task Handle(IChannel channel, ShopEvent message, CancellationToken ct)
    {
        if (!Guid.TryParse(message.Read<PaidOrder>().Owner, out var owner))
            throw new JsonException("The callback requires a valid shopper identifier.");
        var attempt = await store.Begin(owner, message.EventId, message.OrderId, ct);
        if (attempt is null) return;

        var body = JsonSerializer.SerializeToUtf8Bytes(
            new { id = message.EventId, orderId = message.OrderId, owner, type = "order.paid" });
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        using var mac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256,
            Encoding.UTF8.GetBytes(Configuration["Webhook:Secret"]!));
        mac.AppendData(Encoding.ASCII.GetBytes(timestamp + "."));
        mac.AppendData(body);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/callbacks/{owner}")
        {
            Content = new ByteArrayContent(body)
        };
        request.Content.Headers.ContentType = new("application/json");
        request.Headers.Add("Webhook-Timestamp", timestamp);
        request.Headers.Add("Webhook-Signature", Convert.ToHexString(mac.GetHashAndReset()));
        using var receiver = clients.CreateClient("receiver");
        int? status = null;
        try
        {
            using var response = await receiver.SendAsync(request, ct);
            status = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                await store.Finish(attempt, message.EventId, "Delivered", status, ct);
                return;
            }
        }
        catch (HttpRequestException)
        {
            // A connection failure has no HTTP response to record.
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // A callback timeout remains retryable.
        }
        var retry = attempt.Number < 4 && (status is null or 429 or >= 500);
        await store.Finish(attempt, message.EventId, retry ? "Retrying" : "Failed", status, ct);
        if (retry) throw new HttpRequestException("The local callback delivery will be retried.");
    }
}
