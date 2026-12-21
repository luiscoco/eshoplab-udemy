namespace Shop.Agent.Contracts;

public sealed record ShoppingGoal(string[] ProductTypes, int BudgetMinor)
{
    public bool IsValid() => BudgetMinor is >= 100 and <= 100_000 &&
        ProductTypes is { Length: >= 1 and <= 3 } && ProductTypes.All(IsSupported) &&
        ProductTypes.Distinct(StringComparer.Ordinal).Count() == ProductTypes.Length;

    internal static bool IsSupported(string? type) => type is "mug" or "notebook" or "flask";
}
