namespace Shop.Agent.Contracts;

public sealed record ShoppingGoal(string[] ProductTypes, int BudgetMinor)
{
    public bool IsValid() => BudgetMinor is >= 100 and <= 100_000 &&
        ProductTypes is { Length: >= 1 and <= 3 } && ProductTypes.All(IsSupported) &&
        ProductTypes.Distinct(StringComparer.Ordinal).Count() == ProductTypes.Length;

    public ShoppingRequest ToSearch() =>
        new($"Find {string.Join(" and ", ProductTypes.Select(type => $"one {type}"))}.", BudgetMinor);

    public ShoppingGoal? Apply(ShoppingGoalChange change) => change switch
    {
        { Operation: "set_budget", BudgetMinor: int budget, ProductType: null }
            when budget is >= 100 and <= 100_000 && budget != BudgetMinor => this with { BudgetMinor = budget },
        { Operation: "add_product", BudgetMinor: null, ProductType: { } type }
            when IsSupported(type) && !ProductTypes.Contains(type) =>
                this with { ProductTypes = [.. ProductTypes, type] },
        { Operation: "remove_product", BudgetMinor: null, ProductType: { } type }
            when ProductTypes.Length > 1 && ProductTypes.Contains(type) =>
                this with { ProductTypes = ProductTypes.Where(item => item != type).ToArray() },
        _ => null
    };

    internal static bool IsSupported(string? type) => type is "mug" or "notebook" or "flask";
}

public sealed record ShoppingGoalChange(string Operation, int? BudgetMinor, string? ProductType);
public sealed record ShoppingGoalChangeRequest(ShoppingGoal Goal, string Message)
{
    public bool IsValid() => Goal?.IsValid() == true && !string.IsNullOrWhiteSpace(Message) && Message.Length <= 200;
}

public sealed record ShoppingGoalChangeReply(ShoppingGoalChange Change, string Provider, string Model, int ModelTurns);
