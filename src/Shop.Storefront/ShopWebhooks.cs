using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;

namespace Shop.Storefront;

internal static class ShopWebhooks
{
    public static void MapWebhookManagement(this WebApplication app)
    {
        ShopWebhookDelivery.Map(app);
        app.MapGet("/webhooks", async (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            using var client = await Authorized(http, clients);
            var result = await client.GetFromJsonAsync<SubscriptionResult>("/api/webhooks", ct);
            var body = new StringBuilder("<h1>Webhooks</h1>");
            if (result is not null)
            {
                var options = string.Concat(result.Destinations.Select(key =>
                    $"<option value=\"{ShopBasket.Encode(key)}\">{Name(key)}</option>"));
                body.Append($"""
                    <p>Choose an order event and a configured receiver for signed notifications.</p>
                    <form method="post" action="/webhooks">
                        {ShopBasket.HiddenToken(http, anti)}
                        <label for="destination">Destination</label><select id="destination" name="destination">{options}</select>
                        <label for="event-type">Event</label><select id="event-type" name="eventType">
                            <option value="order.paid">Order paid</option><option value="order.shipped">Order shipped</option>
                        </select>
                        <button class="shop-action" type="submit">Add subscription</button>
                    </form>
                    """);
                body.Append("<h2>Delivery attempts</h2>");
                foreach (var subscription in result.Subscriptions)
                {
                    body.Append($"""
                        <section data-destination="{ShopBasket.Encode(subscription.DestinationKey)}" data-event="{ShopBasket.Encode(subscription.EventType)}">
                        <h3>{Name(subscription.DestinationKey)} · {ShopBasket.Encode(subscription.EventType)}</h3>
                        <p><code>{ShopBasket.Encode(subscription.Destination)}</code></p>
                        <form method="post" action="/webhooks/{subscription.Id}/remove">
                            {ShopBasket.HiddenToken(http, anti)}
                            <button class="shop-action" type="submit">Remove subscription</button>
                        </form>
                        """);
                    if (subscription.Deliveries.Length == 0) body.Append("<p>No webhook deliveries yet.</p>");
                    foreach (var delivery in subscription.Deliveries)
                    {
                        var status = delivery.HttpStatus is int response ? $" · HTTP {response}" : "";
                        body.Append($"""
                            <p data-order="{delivery.OrderId}"><a href="/orders/{delivery.OrderId}">{delivery.OrderId}</a>
                            · {ShopBasket.Encode(delivery.State)} · Attempts {delivery.Attempts}{status}
                            · <a href="/webhooks/{subscription.Id:D}/deliveries/{delivery.EventId:D}">View delivery details</a></p>
                            """);
                    }
                    body.Append("</section>");
                }
            }
            return ShopIdentity.Page("Webhooks", body.ToString());
        }).RequireAuthorization();

        app.MapPost("/webhooks", async (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            await anti.ValidateRequestAsync(http);
            var form = await http.Request.ReadFormAsync(ct);
            using var client = await Authorized(http, clients);
            using var response = await client.PostAsJsonAsync("/api/webhooks",
                new { destinationKey = form["destination"].ToString(), eventType = form["eventType"].ToString() }, ct);
            if (response.StatusCode == HttpStatusCode.BadRequest)
                return ShopBasket.HtmlConflict("Select an available destination and event.", "/webhooks");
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

    internal static async Task<HttpClient> Authorized(HttpContext http, IHttpClientFactory clients)
    {
        var client = clients.CreateClient("webhooks");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await ShopBasket.AccessToken(http));
        return client;
    }

    internal static string Name(string key) => key == "local" ? "Primary receiver" : "Secondary receiver";

    private sealed record SubscriptionResult(Subscription[] Subscriptions, string[] Destinations);
    private sealed record Subscription(Guid Id, string Destination, string DestinationKey, string EventType, Delivery[] Deliveries);
    private sealed record Delivery(Guid EventId, Guid OrderId, int Attempts, string State, int? HttpStatus);
}
