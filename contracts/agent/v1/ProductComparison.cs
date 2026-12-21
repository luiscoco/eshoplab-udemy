namespace Shop.Agent.Contracts;

public sealed record ComparisonFact(int PriceMinor, int AvailableQuantity);

public sealed record ComparisonRequest(ComparisonFact Left, ComparisonFact Right)
{
    public bool IsValid() =>
        Left is { PriceMinor: >= 0, AvailableQuantity: >= 0 } &&
        Right is { PriceMinor: >= 0, AvailableQuantity: >= 0 };

    public ComparisonEvidence ExpectedEvidence() => new(
        Winner(Left.PriceMinor.CompareTo(Right.PriceMinor)),
        Winner(Right.AvailableQuantity.CompareTo(Left.AvailableQuantity)));

    private static string Winner(int order) => order < 0 ? "left" : order > 0 ? "right" : "tie";
}

public sealed record ComparisonEvidence(string LowerPrice, string HigherStock);

public sealed record ComparisonReply(ComparisonEvidence Evidence, string Provider, string Model,
    int LeadTurns, int SpecialistTurns, int SpecialistRuns, int CatalogReads);
