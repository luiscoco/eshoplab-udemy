namespace Shop.Agent.Contracts;

public sealed record FulfillmentCandidate(int Position, int ItemCount);

public sealed record FulfillmentRequest(string Goal, FulfillmentCandidate[] Candidates)
{
    public bool IsValid() => Goal is "oldest" or "fewest_units" &&
        Candidates is { Length: >= 1 and <= 8 } &&
        Candidates.Select((candidate, index) => candidate is not null &&
            candidate.Position == index + 1 && candidate.ItemCount > 0).All(valid => valid);

    public int ExpectedPosition() => Goal == "oldest" ? Candidates[0].Position :
        Candidates.OrderBy(candidate => candidate.ItemCount).ThenBy(candidate => candidate.Position).First().Position;
}

public sealed record FulfillmentReply(int Position, string Provider, string Model, int ModelTurns, int ToolCalls);
