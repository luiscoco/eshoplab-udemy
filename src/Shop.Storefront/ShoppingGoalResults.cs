using Shop.Agent.Contracts;

namespace Shop.Storefront;

internal static class ShoppingGoalResults
{
    internal static async Task<ShopProduct[]> Verify(ShoppingGoal goal, ShoppingReply reply,
        ShopCatalogClient catalog, CancellationToken ct)
    {
        if (reply.Status != "matched" || reply.BudgetMinor != goal.BudgetMinor ||
            reply.Products is not { } picks || picks.Length != goal.ProductTypes.Length)
            return [];

        var ids = picks.Select(item => item.Id).ToArray();
        if (ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length) return [];

        var refreshed = await Task.WhenAll(ids.Select(id => catalog.Find(id, ct)));
        var needed = goal.ProductTypes.ToHashSet(StringComparer.Ordinal);
        var verified = new List<ShopProduct>();
        for (var index = 0; index < ids.Length; index++)
        {
            if (refreshed[index] is not { Currency: "EUR", AvailableQuantity: > 0, PriceMinor: >= 0 } item ||
                item.Id != ids[index])
                return [];

            var words = item.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var matches = goal.ProductTypes.Where(type => words.Contains(type, StringComparer.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1 || !needed.Remove(matches[0])) return [];
            verified.Add(item);
        }
        return needed.Count == 0 && verified.Sum(item => (long)item.PriceMinor) < goal.BudgetMinor
            ? verified.ToArray() : [];
    }
}
