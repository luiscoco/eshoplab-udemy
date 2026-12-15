using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Shop.Catalog.Seed;

internal static class CatalogFixtureReader
{
    private static readonly JsonSerializerOptions Serializer = new(JsonSerializerDefaults.Web);

    public static async Task<IReadOnlyList<FixtureProduct>> ReadAsync(CancellationToken ct)
    {
        var fixtureRoot = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Catalog");
        var mediaRoot = Path.Combine(fixtureRoot, "media");
        await using var manifest = File.OpenRead(Path.Combine(fixtureRoot, "catalog.seed.json"));
        var bundle = await JsonSerializer.DeserializeAsync<FixtureBundle>(manifest, Serializer, ct)
                     ?? throw new InvalidDataException("Catalog manifest is empty.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in bundle.Products)
        {
            if (item.Id == Guid.Empty || !seen.Add(item.Sku) || string.IsNullOrWhiteSpace(item.Sku)
                || string.IsNullOrWhiteSpace(item.Name) || item.PriceMinor < 0 || item.AvailableQuantity < 0)
                throw new InvalidDataException($"Invalid fixture product {item.Sku}.");
            var fileName = item.Image.FileName;
            if (!Regex.IsMatch(fileName, @"\A[a-z0-9-]+\.png\z", RegexOptions.CultureInvariant))
                throw new InvalidDataException($"Invalid fixture image name for {item.Sku}.");
            var path = Path.Combine(mediaRoot, fileName);
            if (!File.Exists(path))
                throw new InvalidDataException($"Fixture image missing for {item.Sku}.");
            await using var imageStream = File.OpenRead(path);
            var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(imageStream, ct));
            if (!actualHash.Equals(item.Image.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Image checksum mismatch for {item.Sku}.");
        }
        return bundle.Products;
    }
}

internal sealed record FixtureBundle(List<FixtureProduct> Products);
internal sealed record FixtureProduct(Guid Id, string Sku, string Name, int PriceMinor,
    int AvailableQuantity, FixtureImage Image, string Category, string Description, string Currency, string Brand);
internal sealed record FixtureImage(string FileName, string Sha256, string AltText);
