using System.Net;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;

namespace Shop.Storefront;

internal static class ShopOrderOperator
{
    public static void MapOrderOperator(this WebApplication app)
    {
        var operations = app.MapGroup("/operator/orders").RequireAuthorization("operator");
        ShopFulfillmentReview.Map(operations);
        operations.MapGet("", async (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            using var orders = await ShopCheckout.OrdersClient(http, clients);
            var queue = await orders.GetFromJsonAsync<Shipment[]>("/api/order-operations", ct) ?? [];
            var page = new StringBuilder("""
                <h1>Orders ready to ship</h1>
                <p><a href="/operator/orders/triage">Open fulfillment review</a></p>
                """);
            if (queue.Length == 0) page.Append("<p>No paid orders are waiting for shipment.</p>");
            foreach (var item in queue)
                page.Append($"""
                    <form id="ship-{item.Id}" method="post" action="/operator/orders/{item.Id}/ship" data-order="{item.Id}">
                        {ShopBasket.HiddenToken(http, anti)}
                        <p>Order <code>{item.Id}</code></p>
                        <button class="shop-action" type="submit">Ship order</button>
                    </form>
                    """);
            return ShopIdentity.Page("Orders ready to ship", page.ToString());
        });
        operations.MapPost("/{id:guid}/ship", async (Guid id, HttpContext http, IHttpClientFactory clients,
            IAntiforgery anti, CancellationToken ct) =>
        {
            await anti.ValidateRequestAsync(http);
            using var orders = await ShopCheckout.OrdersClient(http, clients);
            using var response = await orders.PostAsync($"/api/order-operations/{id}/ship", null, ct);
            if (response.StatusCode == HttpStatusCode.Conflict)
                return ShopBasket.HtmlConflict("Refresh the shipping queue before trying again.", "/operator/orders");
            if (response.StatusCode == HttpStatusCode.NotFound) return Results.NotFound();
            response.EnsureSuccessStatusCode();
            return Results.Redirect("/operator/orders");
        });
    }

    private sealed record Shipment(Guid Id);
}
