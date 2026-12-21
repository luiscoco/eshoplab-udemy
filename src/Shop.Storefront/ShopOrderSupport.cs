using System.Net;

namespace Shop.Storefront;

internal static class ShopOrderSupport
{
    public static void MapOrderSupport(this WebApplication app)
    {
        app.MapGet("/orders/{id:guid}/support", async (Guid id, HttpContext http, IHttpClientFactory clients,
            CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            var order = await ReadOwnedOrder(id, http, clients, ct);
            return order is null ? Results.NotFound() : Page(order);
        }).RequireAuthorization();
    }

    private static async Task<OwnedOrder?> ReadOwnedOrder(Guid id, HttpContext http, IHttpClientFactory clients,
        CancellationToken ct)
    {
        using var orders = await ShopCheckout.OrdersClient(http, clients);
        using var response = await orders.GetAsync($"/api/orders/{id:D}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        var facts = await response.Content.ReadFromJsonAsync<OwnedOrder>(ct);
        return facts?.Id == id ? facts : null;
    }

    private static IResult Page(OwnedOrder order) => ShopIdentity.Page("Order support", $"""
        <h1>Order support</h1>
        <p>These details come from your order history.</p>
        <p class="shop-order-reference">Order ID <code>{order.Id:D}</code></p>
        <section class="shop-summary" aria-labelledby="verified-order-status">
          <h2 id="verified-order-status">Verified order status</h2>
          <p data-testid="order-support-status">{ShopBasket.Encode(ShopCheckout.DisplayStatus(order.Status))}</p>
        </section>
        <p><a class="shop-action" href="/orders/{order.Id:D}">View order timeline</a></p>
        """);

    private sealed record OwnedOrder(Guid Id, string Status);
}
