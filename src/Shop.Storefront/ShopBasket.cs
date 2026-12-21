using BasketClient = global::Shop.Basket.Contracts.Basket.BasketClient;
using System.Text;
using System.Text.Encodings.Web;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Shop.Basket.Contracts;

namespace Shop.Storefront;

internal static class ShopBasket
{
    public static void MapBasket(this WebApplication app)
    {
        app.MapGet("/basket", async (HttpContext http, BasketClient client, ShopCatalogClient catalog,
            IAntiforgery anti, CancellationToken ct) =>
        {
            var snapshot = await Read(client, http, ct);
            const string title = "<h1>Your basket</h1>";
            if (snapshot.Lines.Count == 0)
                return ShopIdentity.Page("Empty basket", title + """
                    <p>Your basket is empty.</p><a class="shop-action" href="/products">Browse the catalog</a>
                    """, wide: true);
            var html = new StringBuilder();
            var token = HiddenToken(http, anti);
            long total = 0;
            var currency = "EUR";
            foreach (var line in snapshot.Lines)
            {
                var id = Guid.Parse(line.ProductId);
                var product = await catalog.Find(id, ct);
                if (product is not null)
                {
                    total += product.PriceMinor * (long)line.Quantity;
                    currency = product.Currency;
                }
                var label = Encode(product?.Name ?? "Unavailable product");
                var price = product is null ? "" : $"<p>{Encode(ShopCatalogClient.Price(product.PriceMinor, product.Currency))} each</p>";
                var picture = product?.ImageUrl is null
                    ? "<span class=\"shop-basket-placeholder\" aria-hidden=\"true\"></span>"
                    : $"<img src=\"/product-images/{id}\" alt=\"\" width=\"96\" height=\"96\" loading=\"lazy\">";
                var name = product is null ? label : $"<a href=\"/products/{id}\">{label}</a>";
                html.Append($"""
                    <section class="shop-line">
                      {picture}
                      <div>
                      <h2>{name}</h2>
                      {price}
                      <form method="post" action="/basket/quantity">
                        {token}
                        <input type="hidden" name="productId" value="{id}">
                        <input type="hidden" name="basketVersion" value="{Encode(snapshot.Version)}">
                        <div class="shop-line-controls">
                          <label for="quantity-{id}">Quantity
                            <input id="quantity-{id}" name="quantity" type="number" min="1" max="99" value="{line.Quantity}">
                          </label>
                          <button class="shop-action shop-secondary" type="submit" name="action" value="update">Update</button>
                          <button class="shop-action shop-secondary" type="submit" name="action" value="remove" formnovalidate>Remove</button>
                        </div>
                      </form>
                      </div>
                    </section>
                    """);
            }
            return ShopIdentity.Page("Your basket", $"""
                {title}
                <div class="shop-purchase-layout">
                  <section aria-label="Basket items">{html}</section>
                  <aside class="shop-summary" aria-labelledby="basket-summary">
                    <h2 id="basket-summary">Basket summary</h2>
                    <p class="shop-summary-total"><span>Total</span><strong>{Encode(ShopCatalogClient.Price(total, currency))}</strong></p>
                    <a class="shop-action" href="/checkout">Checkout</a>
                    <a href="/products">Continue shopping</a>
                  </aside>
                </div>
                """, wide: true);
        }).RequireAuthorization();

        app.MapPost("/basket/add", (HttpContext http, BasketClient client, ShopCatalogClient catalog,
            IAntiforgery anti, CancellationToken ct) => Change(http, client, catalog, anti, adding: true, ct)).RequireAuthorization();
        app.MapPost("/basket/quantity", (HttpContext http, BasketClient client, ShopCatalogClient catalog,
            IAntiforgery anti, CancellationToken ct) => Change(http, client, catalog, anti, adding: false, ct)).RequireAuthorization();
    }

    private static async Task<IResult> Change(HttpContext http, BasketClient client, ShopCatalogClient catalog,
        IAntiforgery anti, bool adding, CancellationToken ct)
    {
        await anti.ValidateRequestAsync(http);
        var form = await http.Request.ReadFormAsync(ct);
        if (!Guid.TryParse(form["productId"].ToString(), out var id)) return Results.BadRequest();
        var snapshot = await Read(client, http, ct);
        var previous = snapshot.Lines.SingleOrDefault(line => line.ProductId == id.ToString());
        var requested = 0;
        if (adding)
        {
            var product = await catalog.Find(id, ct);
            if (product is null || product.AvailableQuantity == 0) return Results.Conflict("This product is unavailable.");
            requested = (previous?.Quantity ?? 0) + 1;
        }
        else if (form["action"] != "remove" && (!int.TryParse(form["quantity"], out requested) || requested < 1))
            return Results.BadRequest("Enter a positive quantity.");
        if (requested > 99) return Results.BadRequest("The maximum quantity per product is 99.");

        var replacement = new ReplaceBasketRequest { ExpectedVersion = adding ? snapshot.Version : form["basketVersion"].ToString() };
        replacement.Lines.AddRange(snapshot.Lines.Where(line => line.ProductId != id.ToString()));
        if (requested > 0) replacement.Lines.Add(new BasketLine { ProductId = id.ToString(), Quantity = requested });
        try
        {
            await client.ReplaceBasketAsync(replacement, await Credentials(http), cancellationToken: ct);
        }
        catch (RpcException error) when (error.StatusCode == StatusCode.Aborted)
        {
            return HtmlConflict("Your basket has changed. Open the current basket and apply the edit again.", "/basket");
        }
        return Results.Redirect("/basket");
    }

    internal static async Task<BasketSnapshot> Read(BasketClient client, HttpContext http, CancellationToken ct) =>
        await client.GetBasketAsync(new GetBasketRequest(), await Credentials(http), cancellationToken: ct);

    internal static async Task<string> AccessToken(HttpContext http) =>
        await http.GetTokenAsync(ShopIdentity.Cookie, "access_token") ?? throw new InvalidOperationException("Sign in again to refresh your session.");

    internal static async Task<Metadata> Credentials(HttpContext http) => new() { { "authorization", "Bearer " + await AccessToken(http) } };

    internal static string HiddenToken(HttpContext http, IAntiforgery anti)
    {
        var token = anti.GetAndStoreTokens(http);
        return $"<input type=\"hidden\" name=\"{Encode(token.FormFieldName)}\" value=\"{Encode(token.RequestToken!)}\">";
    }

    internal static IResult HtmlConflict(string message, string link) => ShopIdentity.Page("Review your request",
        $"<h1>Review your request</h1><p role=\"alert\">{Encode(message)}</p><a class=\"shop-action\" href=\"{Encode(link)}\">Continue</a>",
        statusCode: StatusCodes.Status409Conflict);

    internal static string Encode(string value) => HtmlEncoder.Default.Encode(value);
}
