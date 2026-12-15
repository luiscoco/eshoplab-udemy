using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;

namespace Shop.Storefront;

internal static class ShopWebhooks
{
    public static void MapWebhookManagement(this WebApplication app)
    {
        app.MapGet("/webhooks", async (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            using var client = await Authorized(http, clients);
            var result = await client.GetFromJsonAsync<SubscriptionResult>("/api/webhooks", ct);
            var body = new StringBuilder("<h1>Webhooks</h1>");
            var subscription = result?.Subscription;
            if (subscription is null)
            {
                body.Append($"""
                    <p>Register the local receiver to see signed notifications for paid orders.</p>
                    <form method="post" action="/webhooks">
                       {ShopBasket.HiddenToken(http, anti)}
                       <button class="shop-action" type="submit">Register local receiver</button>
                    </form>
                    """);
            }
            else
            {
                body.Append($"""
                    <p>Destination <code>{ShopBasket.Encode(subscription.Destination)}</code></p>
                    <p>Event <code>order.paid</code></p>
                    <form method="post" action="/webhooks/{subscription.Id}/remove">
                       {ShopBasket.HiddenToken(http, anti)}
                       <button class="shop-action" type="submit">Remove subscription</button>
                    </form>
                    <h2>Delivery attempts</h2>
                    """);
                if (subscription.Deliveries.Length == 0) body.Append("<p>No webhook deliveries yet.</p>");
                foreach (var delivery in subscription.Deliveries)
                {
                    var status = delivery.HttpStatus is int response ? $" · HTTP {response}" : "";
                    body.Append($"<p data-order=\"{delivery.OrderId}\"><a href=\"/orders/{delivery.OrderId}\">{delivery.OrderId}</a> · {ShopBasket.Encode(delivery.State)} · Attempts {delivery.Attempts}{status}</p>");
                }
            }
            return ShopIdentity.Page("Webhooks", body.ToString());
        }).RequireAuthorization();

        app.MapPost("/webhooks", async (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            await anti.ValidateRequestAsync(http);
            using var client = await Authorized(http, clients);
            using var response = await client.PostAsync("/api/webhooks", null, ct);
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
                return ShopBasket.HtmlConflict("The configured receiver is unavailable. Try again after it starts.", "/webhooks");
            response.EnsureSuccessStatusCode();
            return Results.Redirect("/webhooks");
        }).RequireAuthorization();

        app.MapPost("/webhooks/{id:guid}/remove", async (Guid id, HttpContext http, IHttpClientFactory clients,
            IAntiforgery anti, CancellationToken ct) =>
        {
            await anti.ValidateRequestAsync(http);
            using var client = await Authorized(http, clients);
            using var response = await client.DeleteAsync($"/api/webhooks/{id}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return Results.NotFound();
            response.EnsureSuccessStatusCode();
            return Results.Redirect("/webhooks");
        }).RequireAuthorization();
    }

    private static async Task<HttpClient> Authorized(HttpContext http, IHttpClientFactory clients)
    {
        var client = clients.CreateClient("webhooks");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await ShopBasket.AccessToken(http));
        return client;
    }

    private sealed record SubscriptionResult(Subscription? Subscription);
    private sealed record Subscription(Guid Id, string Destination, Delivery[] Deliveries);
    private sealed record Delivery(Guid OrderId, int Attempts, string State, int? HttpStatus);
}
