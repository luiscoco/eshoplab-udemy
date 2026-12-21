using Shop.Agent.Contracts;

namespace Shop.Agent;

internal static class OrderHelpEndpoint
{
    internal static async Task<IResult> Explain(OrderHelpRequest request, ShoppingSdkClient sdk, CancellationToken ct)
    {
        if (!request.IsValid()) return Results.BadRequest();

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(35));
        try
        {
            return Results.Ok(await sdk.Explain(request, deadline.Token));
        }
        catch (AgentUnavailableException)
        {
            return Results.Problem("Order guidance is temporarily unavailable.", statusCode: 503);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Results.Problem("Order guidance exceeded its deadline.", statusCode: 504);
        }
    }
}
