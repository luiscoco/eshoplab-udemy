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
            var html = new StringBuilder("<h1>Your basket</h1>");
            if (snapshot.Lines.Count == 0)
                return ShopIdentity.Page("Empty basket", html + "<p>Your basket is empty.</p><a href=\"/products\">Browse the catalog</a>");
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
                html.Append($"""
                    <section class="shop-line">
                      <h2>{label}</h2>
                      <form method="post" action="/basket/quantity">
                        {token}
                        <input type="hidden" name="productId" value="{id}">
                        <input type="hidden" name="basketVersion" value="{Encode(snapshot.Version)}">
                        <label for="quantity-{id}">Quantity</label>
                        <input id="quantity-{id}" name="quantity" type="number" min="1" max="99" value="{line.Quantity}">
                        <button class="shop-action" type="submit" name="action" value="update">Update</button>
                        <button class="shop-action" type="submit" name="action" value="remove" formnovalidate>Remove</button>
                      </form>
                    </section>
                    """);
            }
            html.Append($"<p>Total <strong>{Encode(ShopCatalogClient.Price(total, currency))}</strong></p>");
            html.Append("<a class=\"shop-action\" href=\"/checkout\">Checkout</a>");
            return ShopIdentity.Page("Your basket", html.ToString());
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

    private static async Task<Metadata> Credentials(HttpContext http) => new() { { "authorization", "Bearer " + await AccessToken(http) } };

    internal static string HiddenToken(HttpContext http, IAntiforgery anti)
    {
        var token = anti.GetAndStoreTokens(http);
        return $"<input type=\"hidden\" name=\"{Encode(token.FormFieldName)}\" value=\"{Encode(token.RequestToken!)}\">";
    }

    internal static IResult HtmlConflict(string message, string link) => Results.Content(
        $"<!doctype html><meta charset=\"utf-8\"><title>Review your request</title><p>{Encode(message)}</p><a href=\"{link}\">Continue</a>",
        "text/html; charset=utf-8", statusCode: StatusCodes.Status409Conflict);

    internal static string Encode(string value) => HtmlEncoder.Default.Encode(value);
}
