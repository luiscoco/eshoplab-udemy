using Microsoft.EntityFrameworkCore;
using Shop.Catalog.Data;

internal static class CatalogSearch
{
    private static readonly Dictionary<string, string> Vocabulary = new(StringComparer.OrdinalIgnoreCase)
    {
        ["coffee"] = "hot-drink", ["mug"] = "hot-drink", ["tea"] = "hot-drink", ["stoneware"] = "hot-drink",
        ["flask"] = "bottle", ["water"] = "bottle", ["drinkware"] = "bottle", ["bottle"] = "bottle",
        ["bag"] = "carry", ["backpack"] = "carry", ["pack"] = "carry", ["canvas"] = "carry",
        ["notebook"] = "paper", ["paper"] = "paper", ["journal"] = "paper", ["stationery"] = "paper"
    };

    public static void MapFixtureSearch(this WebApplication app)
    {
        app.MapGet("/api/v1/products/search", async (string? q, CatalogDbContext db, CancellationToken ct) =>
        {
            if (!app.Configuration.GetValue<bool>("Search:Enabled")) return Results.NotFound();
            var provider = app.Configuration["Search:Provider"] ?? "Fixture";
            if (provider != "Fixture") return Results.Json(new { message = "Use the regular catalog while search is unavailable." }, statusCode: 503);
            if (string.IsNullOrWhiteSpace(q) || q.Length > 120) return Results.BadRequest(new { message = "Enter 1 to 120 characters." });
            var query = Features(q);
            var products = await db.Products.AsNoTracking().Where(item => item.IsActive).ToListAsync(ct);
            var ranked = products.Select(product => new { product.Id, product.Name, score = Score(query, Features(product.Name + " " + product.Description)) })
                .Where(product => product.score > 0).OrderByDescending(product => product.score).ThenBy(product => product.Name)
                .ThenBy(product => product.Id).Take(12).ToArray();
            return Results.Ok(new { provider, model = "fixture-v1", items = ranked });
        });
    }

    private static HashSet<string> Features(string value) => value
        .Split([' ', ',', '.', '!', '?', '-'], StringSplitOptions.RemoveEmptyEntries)
        .Where(Vocabulary.ContainsKey).Select(word => Vocabulary[word]).ToHashSet(StringComparer.Ordinal);

    private static double Score(HashSet<string> query, HashSet<string> product) => query.Count == 0 || product.Count == 0
        ? 0 : query.Count(product.Contains) / Math.Sqrt(query.Count * product.Count);
}
