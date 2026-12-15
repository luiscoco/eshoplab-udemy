using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shop.Catalog.Data;

internal static class CatalogManagement
{
    public static void MapCatalogManagement(this WebApplication app)
    {
        var products = app.MapGroup("/api/v1/products").RequireAuthorization("catalog-operator");
        products.MapPost("", async (ProductChange change, CatalogDbContext db, CancellationToken ct) =>
        {
            if (!Valid(change)) return Results.BadRequest(new { message = "Enter a SKU, name, product type, brand and a valid EUR price." });
            var item = new Product { Id = Guid.NewGuid(), Sku = change.Sku!.Trim().ToUpperInvariant() };
            Apply(item, change);
            db.Products.Add(item);
            if (!await Save(db, ct)) return Results.Conflict(new { message = "This SKU is already in use." });
            return Results.Created($"/api/v1/products/{item.Id}", CatalogEndpoints.View(item));
        }).Produces<CatalogProduct>(StatusCodes.Status201Created);
        products.MapPut("/{id:guid}", async (Guid id, ProductChange change, CatalogDbContext db, CancellationToken ct) =>
        {
            if (!Valid(change)) return Results.BadRequest(new { message = "Enter a SKU, name, product type, brand and a valid EUR price." });
            var item = await db.Products.SingleOrDefaultAsync(item => item.Id == id && item.IsActive, ct);
            if (item is null) return Results.NotFound();
            item.Sku = change.Sku!.Trim().ToUpperInvariant();
            Apply(item, change);
            if (!await Save(db, ct)) return Results.Conflict(new { message = "This SKU is already in use." });
            return Results.Ok(CatalogEndpoints.View(item));
        }).Produces<CatalogProduct>();
        products.MapDelete("/{id:guid}", async (Guid id, CatalogDbContext db, CancellationToken ct) =>
        {
            // Hide the listing while preserving order snapshots and inventory reservations.
            var updated = await db.Products.Where(item => item.Id == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.IsActive, false), ct);
            return updated == 0 ? Results.NotFound() : Results.NoContent();
        });
    }

    private static bool Valid(ProductChange change) =>
        Fits(change.Sku, 40) && Fits(change.Name, 160) && Fits(change.Category, 100) && Fits(change.Brand, 100)
        && (change.Description?.Length ?? 0) <= 1600 && change.PriceMinor >= 0;

    private static bool Fits(string? value, int length) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= length;

    private static void Apply(Product item, ProductChange change)
    {
        item.Name = change.Name!.Trim();
        item.Category = change.Category!.Trim();
        item.Brand = change.Brand!.Trim();
        item.Description = change.Description?.Trim() ?? "";
        item.PriceMinor = change.PriceMinor;
        item.Currency = "EUR";
    }

    private static async Task<bool> Save(CatalogDbContext db, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { return false; }
    }

    private sealed record ProductChange(string? Sku, string? Name, string? Category, string? Brand, string? Description, int PriceMinor);
}
