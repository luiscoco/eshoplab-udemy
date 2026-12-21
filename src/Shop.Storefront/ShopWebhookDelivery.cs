using System.Net;

namespace Shop.Storefront;

internal static class ShopWebhookDelivery
{
    private const string Route = "/webhooks/{subscriptionId:guid}/deliveries/{eventId:guid}";

    internal static void Map(WebApplication app)
    {
        app.MapGet(Route, async (Guid subscriptionId, Guid eventId, HttpContext http, IHttpClientFactory clients,
            CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            var detail = await Read(subscriptionId, eventId, http, clients, ct);
            return detail is null ? Results.NotFound() : Page(detail);
        }).RequireAuthorization();
    }

    private static async Task<DeliveryDetail?> Read(Guid subscriptionId, Guid eventId, HttpContext http,
        IHttpClientFactory clients, CancellationToken ct)
    {
        using var api = await ShopWebhooks.Authorized(http, clients);
        using var response = await api.GetAsync($"/api/webhooks/{subscriptionId:D}/deliveries/{eventId:D}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DeliveryDetail>(ct);
    }

    private static IResult Page(DeliveryDetail detail)
    {
        var response = detail.HttpStatus is int status ? $"HTTP {status}" : "No HTTP response recorded";
        return ShopIdentity.Page("Webhook delivery", $"""
            <h1>Webhook delivery</h1>
            <p><a href="/webhooks">Back to delivery history</a></p>
            <h2>{ShopWebhooks.Name(detail.DestinationKey)}</h2>
            <dl>
                <dt>Event</dt><dd>{ShopBasket.Encode(detail.EventType)}</dd>
                <dt>State</dt><dd data-testid="webhook-state">{ShopBasket.Encode(detail.State)}</dd>
                <dt>Attempts</dt><dd data-testid="webhook-attempts">{detail.Attempts}</dd>
                <dt>Receiver response</dt><dd data-testid="webhook-response">{response}</dd>
            </dl>
            <p><a href="/orders/{detail.OrderId:D}">View linked order</a></p>
            """, wide: true);
    }

    private sealed record DeliveryDetail(Guid EventId, Guid OrderId, string DestinationKey, string EventType,
        int Attempts, string State, int? HttpStatus);
}
