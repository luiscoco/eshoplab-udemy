using Shop.Agent.Contracts;

namespace Shop.Agent;

internal static class ShoppingGoalEndpoint
{
    internal static async Task<IResult> Propose(ShoppingGoalChangeRequest request, ShoppingSdkClient sdk, CancellationToken ct)
    {
        if (!request.IsValid()) return Results.BadRequest();

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(25));
        try { return Results.Ok(await sdk.ProposeGoalChange(request, deadline.Token)); }
        catch (AgentUnavailableException)
        {
            return Results.Problem("A shopping goal change could not be proposed.", statusCode: 503);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Results.Problem("The shopping follow-up exceeded its deadline.", statusCode: 504);
        }
    }
}
