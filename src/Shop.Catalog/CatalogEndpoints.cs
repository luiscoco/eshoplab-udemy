using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Shop.Catalog.Data;

internal static partial class CatalogEndpoints
{
    public static void MapCatalog(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/products");
        group.MapGet("", async (int? page, int? pageSize, string? category, string? brand, CatalogDbContext db, CancellationToken ct) =>
        {
            var number = page ?? 1;
            var size = pageSize ?? 12;
            var offset = ((long)number - 1) * size;
            if (number < 1 || size is < 1 or > 48 || offset > int.MaxValue || category?.Length > 100 || brand?.Length > 100)
                return Results.BadRequest(new { message = "Use a valid page and a page size from 1 to 48." });

            var all = db.Products.AsNoTracking().Where(item => item.IsActive);
            var byCategory = FilterCategory(all, category);
            var byBrand = FilterBrand(all, brand);
            var search = FilterBrand(byCategory, brand);
            var total = await search.CountAsync(ct);
            var products = await search.OrderBy(item => item.Name).ThenBy(item => item.Id)
                .Skip((int)offset).Take(size).ToArrayAsync(ct);
            var facets = await ReadFacets(byCategory, byBrand, ct);
            return Results.Ok(new CatalogPage(number, size, total, facets.Types.Select(item => item.Name).ToArray(),
                facets.Types, facets.Brands, products.Select(View).ToArray()));
        }).Produces<CatalogPage>();
        group.MapGet("/facets", async (string? category, string? brand, CatalogDbContext db, CancellationToken ct) =>
        {
            if (category?.Length > 100 || brand?.Length > 100) return Results.BadRequest();
            var all = db.Products.AsNoTracking().Where(item => item.IsActive);
            return Results.Ok(await ReadFacets(FilterCategory(all, category), FilterBrand(all, brand), ct));
        }).Produces<CatalogFacets>();
        group.MapPost("/batch", async (CatalogBatch batch, CatalogDbContext db, CancellationToken ct) =>
        {
            if (batch.Ids is not { Length: > 0 and <= 100 } || batch.Ids.Any(id => id == Guid.Empty))
                return Results.BadRequest(new { message = "Send between 1 and 100 product IDs." });
            var ids = batch.Ids.Distinct().ToArray();
            var products = await db.Products.AsNoTracking().Where(item => item.IsActive && ids.Contains(item.Id)).ToListAsync(ct);
            var byId = products.ToDictionary(item => item.Id);
            var found = ids.Where(byId.ContainsKey).Select(id => View(byId[id])).ToArray();
            return Results.Ok(new CatalogBatchResult(found, ids.Where(id => !byId.ContainsKey(id)).ToArray()));
        }).Produces<CatalogBatchResult>();
        group.MapGet("/{id:guid}", async (Guid id, CatalogDbContext db, CancellationToken ct) =>
        {
            var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id && item.IsActive, ct);
            return product is null ? Results.NotFound() : Results.Ok(View(product));
        });
        group.MapGet("/{id:guid}/image", async (Guid id, CatalogDbContext db, CancellationToken ct) =>
        {
            var name = await db.Products.AsNoTracking().Where(item => item.Id == id && item.IsActive)
                .Select(item => item.ImageFileName).SingleOrDefaultAsync(ct);
            if (name is null || !ImageName().IsMatch(name))
                return Results.NotFound();
            var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Catalog", "media", name);
            return File.Exists(path) ? Results.File(path, "image/png") : Results.NotFound();
        });
    }

    internal static CatalogProduct View(Product item) => new(
        item.Id, item.Sku, item.Name, item.Category, item.Brand, item.Description, item.PriceMinor, item.Currency,
        item.AvailableQuantity, item.ImageFileName is null ? null : $"/api/v1/products/{item.Id}/image", item.ImageAltText);

    private static IQueryable<Product> FilterCategory(IQueryable<Product> query, string? value)
    {
        var term = value?.Trim().ToLowerInvariant();
        return string.IsNullOrEmpty(term) ? query : query.Where(item => item.Category.ToLower() == term);
    }

    private static IQueryable<Product> FilterBrand(IQueryable<Product> query, string? value)
    {
        var term = value?.Trim().ToLowerInvariant();
        return string.IsNullOrEmpty(term) ? query : query.Where(item => item.Brand.ToLower() == term);
    }

    private static async Task<CatalogFacets> ReadFacets(IQueryable<Product> byCategory, IQueryable<Product> byBrand, CancellationToken ct)
    {
        var types = await byBrand.GroupBy(item => item.Category).OrderBy(group => group.Key)
            .Select(group => new FacetCount(group.Key, group.Count())).ToArrayAsync(ct);
        var brands = await byCategory.GroupBy(item => item.Brand).OrderBy(group => group.Key)
            .Select(group => new FacetCount(group.Key, group.Count())).ToArrayAsync(ct);
        return new(types, brands);
    }

    [GeneratedRegex(@"\A[a-z0-9-]+\.png\z", RegexOptions.CultureInvariant)]
    private static partial Regex ImageName();
}

internal sealed record CatalogBatch(Guid[]? Ids);
internal sealed record CatalogBatchResult(CatalogProduct[] Items, Guid[] MissingIds);
internal sealed record FacetCount(string Name, int Count);
internal sealed record CatalogFacets(FacetCount[] Types, FacetCount[] Brands);
internal sealed record CatalogPage(int Page, int PageSize, int Total, string[] Categories,
    FacetCount[] Types, FacetCount[] Brands, CatalogProduct[] Items);
internal sealed record CatalogProduct(Guid Id, string Sku, string Name, string Category, string Brand, string Description,
    int PriceMinor, string Currency, int AvailableQuantity, string? ImageUrl, string? AltText);
