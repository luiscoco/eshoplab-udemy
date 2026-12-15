using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Shop.Catalog.Data;

internal static partial class CatalogEndpoints
{
    public static void MapCatalog(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/products");
        group.MapGet("", async (int? page, int? pageSize, string? category, CatalogDbContext db, CancellationToken ct) =>
        {
            var number = page ?? 1;
            var size = pageSize ?? 12;
            var offset = ((long)number - 1) * size;
            if (number < 1 || size is < 1 or > 48 || offset > int.MaxValue || category?.Length > 100)
                return Results.BadRequest(new { message = "Use a valid page and a page size from 1 to 48." });

            var all = db.Products.AsNoTracking();
            var categories = await all.Select(item => item.Category).Distinct().Order().ToArrayAsync(ct);
            var selected = category?.Trim().ToLowerInvariant();
            var search = string.IsNullOrEmpty(selected) ? all : all.Where(item => item.Category.ToLower() == selected);
            var total = await search.CountAsync(ct);
            var products = await search.OrderBy(item => item.Name).ThenBy(item => item.Id)
                .Skip((int)offset).Take(size).ToArrayAsync(ct);
            return Results.Ok(new { page = number, pageSize = size, total, categories, items = products.Select(View) });
        });
        group.MapGet("/{id:guid}", async (Guid id, CatalogDbContext db, CancellationToken ct) =>
        {
            var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
            return product is null ? Results.NotFound() : Results.Ok(View(product));
        });
        group.MapGet("/{id:guid}/image", async (Guid id, CatalogDbContext db, CancellationToken ct) =>
        {
            var name = await db.Products.AsNoTracking().Where(item => item.Id == id)
                .Select(item => item.ImageFileName).SingleOrDefaultAsync(ct);
            if (name is null || !ImageName().IsMatch(name))
                return Results.NotFound();
            var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Catalog", "media", name);
            return File.Exists(path) ? Results.File(path, "image/png") : Results.NotFound();
        });
    }

    private static object View(Product item) => new
    {
        item.Id, item.Sku, item.Name, item.Category, item.Description, item.PriceMinor, item.Currency,
        item.AvailableQuantity, ImageUrl = item.ImageFileName is null ? null : $"/api/v1/products/{item.Id}/image",
        AltText = item.ImageAltText
    };

    [GeneratedRegex(@"\A[a-z0-9-]+\.png\z", RegexOptions.CultureInvariant)]
    private static partial Regex ImageName();
}
