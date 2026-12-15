using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using Shop.Messaging;

namespace Shop.Webhooks;

internal sealed class DeliveryWorker(WebhookStore store, WebhookDestinations destinations, IConfiguration configuration,
    IHttpClientFactory clients, ILogger<DeliveryWorker> log) : MessageWorker(configuration, log, Broker.WebhooksQueue)
{
    protected override async Task Handle(IChannel channel, ShopEvent message, CancellationToken ct)
    {
        var type = message.Topic switch
        {
            Broker.PaidTopic => "order.paid",
            Broker.ShippedTopic => "order.shipped",
            _ => throw new JsonException("Unsupported webhook topic.")
        };
        if (!Guid.TryParse(message.Read<WebhookOrder>().Owner, out var owner))
            throw new JsonException("The callback requires a valid shopper identifier.");
        var retry = false;
        foreach (var target in await store.Targets(owner, type, ct))
        {
            var attempt = await store.Begin(target.Id, message.EventId, message.OrderId, ct);
            if (attempt is null) continue;
            if (destinations.Find(target.Key) is { } origin)
                retry |= await Deliver(origin, owner, type, message, attempt, ct);
            else
                await store.Finish(attempt, message.EventId, "Failed", null, ct);
        }
        if (retry) throw new HttpRequestException("One or more callback destinations will be retried.");
    }

    private async Task<bool> Deliver(Uri origin, Guid owner, string type, ShopEvent message,
        DeliveryAttempt attempt, CancellationToken ct)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(
            new { id = message.EventId, orderId = message.OrderId, owner, type });
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        using var mac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256,
            Encoding.UTF8.GetBytes(Configuration["Webhook:Secret"]!));
        mac.AppendData(Encoding.ASCII.GetBytes(timestamp + "."));
        mac.AppendData(body);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(origin, $"/callbacks/{owner}"))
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
                return false;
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
        return retry;
    }

    private sealed record WebhookOrder(string Owner);
}
