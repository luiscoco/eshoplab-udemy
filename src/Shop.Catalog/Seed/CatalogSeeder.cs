using System.Data;
using Microsoft.EntityFrameworkCore;
using Shop.Catalog.Data;

namespace Shop.Catalog.Seed;

internal static class CatalogSeeder
{
    public static async Task Apply(CatalogDbContext db, CancellationToken ct)
    {
        var fixtures = await CatalogFixtureReader.ReadAsync(ct);
        if (fixtures.Select(item => item.Id).Distinct().Count() != fixtures.Count)
            throw new InvalidDataException("The starter bundle contains duplicate product IDs.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var existing = await db.Products.AsNoTracking().ToListAsync(ct);
        var bySku = existing.ToDictionary(item => item.Sku, StringComparer.OrdinalIgnoreCase);
        var byId = existing.Select(item => item.Id).ToHashSet();
        var inserted = 0;
        foreach (var item in fixtures)
        {
            if (bySku.TryGetValue(item.Sku, out var saved) && saved.Id == item.Id)
                continue;
            if (saved is not null || byId.Contains(item.Id))
                throw new InvalidDataException($"The existing catalog conflicts with SKU {item.Sku}.");
            db.Products.Add(new Product
            {
                Id = item.Id, Sku = item.Sku, Name = item.Name, Category = item.Category, Brand = item.Brand,
                Description = item.Description, PriceMinor = item.PriceMinor, Currency = item.Currency,
                AvailableQuantity = item.AvailableQuantity, ImageFileName = item.Image.FileName,
                ImageAltText = item.Image.AltText, ImageSha256 = item.Image.Sha256
            });
            inserted++;
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        Console.WriteLine($"Catalog seed inserted {inserted} and skipped {fixtures.Count - inserted} products.");
    }
}
