using System.Text;
using System.Text.Encodings.Web;

namespace Shop.Storefront;

internal static class ShopProductComparison
{
    private const string Path = "/products/compare";

    internal static void MapProductComparison(this WebApplication app) =>
        app.MapGet(Path, Compare);

    private static async Task<IResult> Compare(Guid first, Guid? second, HttpContext http,
        ShopCatalogClient catalog, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (first == Guid.Empty || second == first) return Results.BadRequest();

        if (second.HasValue)
        {
            var pair = await ReadPair(catalog, first, second.Value, ct);
            return pair is null ? Missing() : Page(pair.Left, pair.Right);
        }

        var product = await catalog.Find(first, ct);
        if (product is null) return Missing();
        var options = await catalog.List(product.Category, 1, ct: ct);
        return Page(product, choices: options?.Items.Where(option => option.Id != first).ToArray() ?? []);
    }

    private static async Task<Pair?> ReadPair(ShopCatalogClient catalog, Guid first, Guid second, CancellationToken ct)
    {
        var products = await Task.WhenAll(catalog.Find(first, ct), catalog.Find(second, ct));
        return products is [{ } left, { } right] && left.Id == first && right.Id == second
            ? new Pair(left, right) : null;
    }

    private static IResult Missing() => ShopIdentity.Page("Comparison unavailable",
        "<h1>Comparison unavailable</h1><p>Choose two available Catalog records.</p><a href=\"/products\">Return to the catalog</a>",
        wide: true, statusCode: StatusCodes.Status404NotFound);

    private static IResult Page(ShopProduct first, ShopProduct? second = null, ShopProduct[]? choices = null)
    {
        var body = new StringBuilder("<h1>Compare products</h1>");
        if (choices is { Length: > 0 })
        {
            var options = string.Concat(choices.Select(option =>
                $"<option value=\"{option.Id:D}\">{Encode(option.Name)}</option>"));
            body.Append($"""
                <form method="get" action="{Path}">
                    <input type="hidden" name="first" value="{first.Id:D}">
                    <label for="other-product">Second product</label>
                    <select id="other-product" name="second">{options}</select>
                    <button class="shop-action" type="submit">Compare selected product</button>
                </form>
                """);
        }
        else if (second is null)
            body.Append("<p>No other products in this category are available to compare.</p>");
        else
            body.Append($"""<p><a href="{Path}?first={first.Id:D}">Choose a different second product</a></p>""");

        body.Append("<section class=\"shop-comparison-pair\" aria-label=\"Catalog facts\">");
        body.Append(Card(first, "left"));
        if (second is not null) body.Append(Card(second, "right"));
        body.Append("</section>");
        return ShopIdentity.Page("Compare products", body.ToString(), wide: true);
    }

    private static string Card(ShopProduct product, string side)
    {
        var image = product.ImageUrl is null
            ? "<span>Image unavailable</span>"
            : $"""<img src="/product-images/{product.Id:D}" alt="{Encode(product.AltText ?? product.Name)}" width="90" height="90">""";
        return $"""
            <section class="shop-comparison-item" data-testid="comparison-{side}">
                {image}
                <div>
                    <h2><a href="/products/{product.Id:D}">{Encode(product.Name)}</a></h2>
                    <p data-testid="comparison-price">{Encode(ShopCatalogClient.Price(product.PriceMinor, product.Currency))}</p>
                    <p data-testid="comparison-stock">Available units: {product.AvailableQuantity}</p>
                </div>
            </section>
            """;
    }

    private static string Encode(string value) => HtmlEncoder.Default.Encode(value);

    private sealed record Pair(ShopProduct Left, ShopProduct Right);
}
