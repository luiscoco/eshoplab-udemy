using Microsoft.AspNetCore.Antiforgery;
using Shop.Basket.Contracts;
using BasketClient = global::Shop.Basket.Contracts.Basket.BasketClient;

namespace Shop.Storefront;

internal static class AssistantBasket
{
    public static void MapAssistantBasket(this WebApplication app)
    {
        app.MapGet("/assistant/sign-in", () => Results.Redirect("/assistant")).RequireAuthorization();
        app.MapPost("/assistant/basket-review", Review).RequireAuthorization();
    }

    private static async Task<IResult> Review(HttpContext http, IAntiforgery anti, AssistantBasketTickets tickets,
        BasketClient basket, ShopCatalogClient catalog, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        await anti.ValidateRequestAsync(http);
        var form = await http.Request.ReadFormAsync(ct);
        var draft = tickets.ReadDraft(http.User, form["draft"].ToString());
        if (draft is null)
            return ShopBasket.HtmlConflict("This draft expired or is unavailable. Ask the assistant for a fresh recommendation.", "/assistant");

        var snapshot = await ShopBasket.Read(basket, http, ct);
        var items = await ReadAvailableItems(draft.ProductIds, snapshot, catalog, ct);
        if (items is null || items.Sum(item => (long)item.PriceMinor) >= draft.BudgetMinor)
            return ShopBasket.HtmlConflict("This selection is unavailable within the requested budget. Ask for a fresh recommendation.", "/assistant");

        var lines = string.Concat(items.Select(item => $"""
            <li>{ShopBasket.Encode(item.Name)} · 1 additional unit · {ShopCatalogClient.Price(item.PriceMinor, "EUR")}</li>
            """));
        return ShopIdentity.Page("Review basket draft", $"""
            <h1>Review basket draft</h1>
            <p>These are the items proposed for your basket.</p>
            <ul aria-label="Proposed items">{lines}</ul>
            <p>Proposed addition <strong>{ShopCatalogClient.Price(items.Sum(item => (long)item.PriceMinor), "EUR")}</strong></p>
            <p>Your basket has not changed.</p>
            <a class="shop-action" href="/basket">View current basket</a>
            <a href="/assistant">Return to Shopping Assistant</a>
            """);
    }

    private static async Task<List<ShopProduct>?> ReadAvailableItems(Guid[] ids, BasketSnapshot snapshot,
        ShopCatalogClient catalog, CancellationToken ct)
    {
        var items = new List<ShopProduct>(ids.Length);
        foreach (var id in ids)
        {
            var item = await catalog.Find(id, ct);
            var existing = snapshot.Lines.SingleOrDefault(line => line.ProductId == id.ToString());
            var quantity = (existing?.Quantity ?? 0) + 1;
            if (item is null || item.Id != id || item.Currency != "EUR" || item.PriceMinor < 0
                || quantity > 99 || item.AvailableQuantity < quantity)
                return null;
            items.Add(item);
        }
        return items;
    }
}
