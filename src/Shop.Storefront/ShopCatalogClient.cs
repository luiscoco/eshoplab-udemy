using System.Globalization;
using System.Net;

namespace Shop.Storefront;

internal sealed class ShopCatalogClient(HttpClient api)
{
    public Task<CatalogResult?> List(string? category, int page, string? brand = null, CancellationToken ct = default) =>
        api.GetFromJsonAsync<CatalogResult>($"/api/v1/products?page={page}&pageSize=8&category={Uri.EscapeDataString(category ?? "")}&brand={Uri.EscapeDataString(brand ?? "")}", ct);

    public async Task<ShopProduct?> Find(Guid id, CancellationToken ct = default)
    {
        using var response = await api.GetAsync($"/api/v1/products/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ShopProduct>(ct);
    }

    public async Task<IResult> Image(Guid id, CancellationToken ct)
    {
        using var response = await api.GetAsync($"/api/v1/products/{id}/image", ct);
        if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "image/png")
            return Results.NotFound();
        return Results.File(await response.Content.ReadAsByteArrayAsync(ct), "image/png");
    }

    internal static string Price(long price, string currency) =>
        $"{(price / 100m).ToString("F2", CultureInfo.InvariantCulture)} {currency}";
}

internal sealed record CatalogResult(int Page, int PageSize, int Total, string[] Categories, ShopProduct[] Items,
    CatalogFacet[] Types, CatalogFacet[] Brands);
internal sealed record CatalogFacet(string Name, int Count);
internal sealed record ShopProduct(Guid Id, string Sku, string Name, string Category, string Description,
    int PriceMinor, string Currency, int AvailableQuantity, string? ImageUrl, string? AltText, string? Brand = null);
