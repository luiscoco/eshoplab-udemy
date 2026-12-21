using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Shop.Agent.Contracts;

namespace Shop.Storefront;

internal static class ShopProductComparison
{
    private const string Path = "/products/compare";

    internal static void MapProductComparison(this WebApplication app)
    {
        app.MapGet(Path, Compare);
        app.MapPost(Path, AskSpecialist).RequireAuthorization();
    }

    private static async Task<IResult> Compare(Guid first, Guid? second, HttpContext http,
        ShopCatalogClient catalog, ShoppingAgentClient agent, IAntiforgery anti, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (first == Guid.Empty || second == first) return Results.BadRequest();

        if (second.HasValue)
        {
            var pair = await ReadPair(catalog, first, second.Value, ct);
            return pair is null ? Missing() : PairPage(pair, http, agent, anti);
        }

        var product = await catalog.Find(first, ct);
        if (product is null) return Missing();
        var options = await catalog.List(product.Category, 1, ct: ct);
        return Page(product, choices: options?.Items.Where(option => option.Id != first).ToArray() ?? []);
    }

    private static async Task<IResult> AskSpecialist(HttpContext http, ShopCatalogClient catalog,
        ShoppingAgentClient agent, IAntiforgery anti, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        await anti.ValidateRequestAsync(http);
        var form = await http.Request.ReadFormAsync(ct);
        if (!Guid.TryParse(form["first"], out var first) || !Guid.TryParse(form["second"], out var second) ||
            first == Guid.Empty || second == Guid.Empty || first == second)
            return Results.BadRequest();

        var pair = await ReadPair(catalog, first, second, ct);
        if (pair is null) return Missing();
        if (!agent.Enabled || !pair.SameCurrency) return PairPage(pair, http, agent, anti);

        var snapshot = pair.Snapshot();
        ComparisonReply? reply;
        try { reply = await agent.Compare(snapshot, ct); }
        catch (Exception error) when (error is JsonException or HttpRequestException ||
            error is OperationCanceledException && !ct.IsCancellationRequested)
        {
            reply = null;
        }

        Pair? current;
        try { current = await ReadPair(catalog, first, second, ct); }
        catch (Exception error) when (error is JsonException or HttpRequestException)
        {
            return Results.Problem("Catalog facts could not be refreshed.", statusCode: 503);
        }
        if (current is null) return Missing();
        if (!current.SameCurrency || current.Left.Currency != pair.Left.Currency || current.Snapshot() != snapshot)
            return PairPage(current, http, agent, anti, notice: "Catalog facts changed. Review the current products and try again.");

        return reply is { Provider: "OpenAI Agents SDK", SpecialistRuns: 1, CatalogReads: 1,
                          SpecialistTurns: >= 2 and <= 3, LeadTurns: >= 2 and <= 3 }
            && reply.Evidence == snapshot.ExpectedEvidence()
            ? PairPage(current, http, agent, anti, reply)
            : PairPage(current, http, agent, anti, notice: "Hosted guidance is unavailable. Use the Catalog facts below.");
    }

    private static IResult PairPage(Pair pair, HttpContext http, ShoppingAgentClient agent, IAntiforgery anti,
        ComparisonReply? reply = null, string? notice = null)
    {
        var panel = new StringBuilder();
        if (notice is not null) panel.Append($"<p role=\"status\">{Encode(notice)}</p>");
        if (reply is not null)
            panel.Append($"""
                <section aria-label="Specialist comparison">
                    <h2>Specialist comparison</h2>
                    <p data-testid="comparison-lower-price">Lower price: <strong>{ResultName(pair, reply.Evidence.LowerPrice)}</strong></p>
                    <p data-testid="comparison-higher-stock">More available units: <strong>{ResultName(pair, reply.Evidence.HigherStock)}</strong></p>
                    <p data-testid="comparison-provider">OpenAI Agents SDK · {Encode(reply.Model)}</p>
                    <p data-testid="comparison-trace">compare_catalog_pair · {reply.SpecialistRuns} specialist run · {reply.CatalogReads} snapshot read</p>
                    <p data-testid="comparison-turns">Lead: {reply.LeadTurns} model turns · Specialist: {reply.SpecialistTurns} model turns</p>
                </section>
                """);
        if (agent.Enabled && pair.SameCurrency)
        {
            if (http.User.Identity?.IsAuthenticated == true)
                panel.Append($"""
                    <form method="post" action="{Path}">
                        {ShopBasket.HiddenToken(http, anti)}
                        <input type="hidden" name="first" value="{pair.Left.Id:D}">
                        <input type="hidden" name="second" value="{pair.Right.Id:D}">
                        <button class="shop-action" type="submit">Ask the comparison specialist</button>
                    </form>
                    """);
            else
                panel.Append("""<p>Sign in through <a href="/account">Account</a> to ask the comparison specialist.</p>""");
        }
        return Page(pair.Left, pair.Right, panel: panel.ToString());
    }

    private static string ResultName(Pair pair, string side) => side switch
    {
        "left" => Encode(pair.Left.Name),
        "right" => Encode(pair.Right.Name),
        _ => "Tie"
    };

    private static async Task<Pair?> ReadPair(ShopCatalogClient catalog, Guid first, Guid second, CancellationToken ct)
    {
        var products = await Task.WhenAll(catalog.Find(first, ct), catalog.Find(second, ct));
        return products is [{ } left, { } right] && left.Id == first && right.Id == second
            ? new Pair(left, right) : null;
    }

    private static IResult Missing() => ShopIdentity.Page("Comparison unavailable",
        "<h1>Comparison unavailable</h1><p>Choose two available Catalog records.</p><a href=\"/products\">Return to the catalog</a>",
        wide: true, statusCode: StatusCodes.Status404NotFound);

    private static IResult Page(ShopProduct first, ShopProduct? second = null, ShopProduct[]? choices = null,
        string? panel = null)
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

        body.Append(panel);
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

    private sealed record Pair(ShopProduct Left, ShopProduct Right)
    {
        internal bool SameCurrency => Left.Currency == Right.Currency;

        internal ComparisonRequest Snapshot() =>
            new(new(Left.PriceMinor, Left.AvailableQuantity), new(Right.PriceMinor, Right.AvailableQuantity));
    }
}
