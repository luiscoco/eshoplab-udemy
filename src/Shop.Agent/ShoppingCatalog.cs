using System.Text.RegularExpressions;
using Shop.Agent.Contracts;

namespace Shop.Agent;

internal sealed partial class ShoppingCatalog(HttpClient api)
{
    // The production Catalog remains the source of prices and inventory.
    public async Task<CatalogPick[]> SearchAsync(string query, CancellationToken ct)
    {
        var terms = SearchTerms().Matches(query).Select(match => match.Value.TrimEnd('s')).Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToArray();
        if (terms.Length == 0) return [];
        var products = new List<CatalogPick>();
        for (var page = 1; page <= 4; page++)
        {
            var batch = await api.GetFromJsonAsync<CatalogBatch>($"/api/v1/products?page={page}&pageSize=48", ct)
                ?? throw new HttpRequestException("Catalog did not return a product page.");
            products.AddRange(batch.Items.Where(Sellable));
            if (page * 48 >= batch.Total) break;
        }
        return products.Select(item => new
            {
                Item = item,
                Score = terms.Sum(term => item.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ? 3 :
                    item.Category.Contains(term, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            })
            .Where(item => item.Score > 0).OrderByDescending(item => item.Score).ThenBy(item => item.Item.PriceMinor)
            .ThenBy(item => item.Item.Id).Take(6).Select(item => item.Item).ToArray();
    }

    public async Task<CatalogPick?> DetailsAsync(Guid id, CancellationToken ct)
    {
        using var response = await api.GetAsync($"/api/v1/products/{id:D}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        var product = await response.Content.ReadFromJsonAsync<CatalogPick>(ct);
        return product is not null && product.Id == id && Sellable(product) ? product : null;
    }

    private static bool Sellable(CatalogPick item) => item.AvailableQuantity > 0 && item.PriceMinor >= 0 && item.Currency == "EUR";

    [GeneratedRegex(@"[\p{L}\p{N}]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex SearchTerms();

    private sealed record CatalogBatch(int Total, CatalogPick[] Items);
}
