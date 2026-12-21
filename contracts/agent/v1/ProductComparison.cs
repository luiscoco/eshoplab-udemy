namespace Shop.Agent.Contracts;

public sealed record ComparisonFact(int PriceMinor, int AvailableQuantity);

public sealed record ComparisonRequest(ComparisonFact Left, ComparisonFact Right)
{
    public bool IsValid() =>
        Left is { PriceMinor: >= 0, AvailableQuantity: >= 0 } &&
        Right is { PriceMinor: >= 0, AvailableQuantity: >= 0 };
}

public sealed record ComparisonEvidence(string LowerPrice, string HigherStock)
{
    public bool IsValid() => Side(LowerPrice) && Side(HigherStock);
    private static bool Side(string value) => value is "left" or "right" or "tie";
}

public sealed record ComparisonReply(ComparisonEvidence Evidence, string Provider, string Model,
    int LeadTurns, int SpecialistTurns, int SpecialistRuns, int CatalogReads);
