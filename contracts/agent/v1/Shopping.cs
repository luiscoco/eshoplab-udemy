namespace Shop.Agent.Contracts;

public sealed record ShoppingRequest(string Question, int BudgetMinor);

public sealed record CatalogPick(Guid Id, string Name, string Category, int PriceMinor, string Currency, int AvailableQuantity);

public sealed record ToolTrace(string Tool, string Input, int Matches, long ElapsedMs);

public sealed record ShoppingRun(string Id, long ElapsedMs);

public sealed record ShoppingReply(string Status, string Provider, string Model, int ModelTurns,
    int BudgetMinor, int TotalMinor, CatalogPick[] Products, ToolTrace[] Trace)
{
    public ShoppingRun? Run { get; init; }
}
