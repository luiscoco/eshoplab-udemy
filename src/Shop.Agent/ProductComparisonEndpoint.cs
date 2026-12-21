using Shop.Agent.Contracts;

namespace Shop.Agent;

internal static class ProductComparisonEndpoint
{
    internal static async Task<IResult> Compare(ComparisonRequest request, ShoppingSdkClient sdk, CancellationToken ct)
    {
        if (!request.IsValid()) return Results.BadRequest();

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(42));
        try
        {
            return Results.Ok(await sdk.Compare(request, deadline.Token));
        }
        catch (AgentUnavailableException)
        {
            return Results.Problem("Product comparison guidance is unavailable.", statusCode: 503);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Results.Problem("The comparison run exceeded its deadline.", statusCode: 504);
        }
    }
}
