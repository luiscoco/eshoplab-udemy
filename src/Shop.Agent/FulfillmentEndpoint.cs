using Shop.Agent.Contracts;

namespace Shop.Agent;

internal static class FulfillmentEndpoint
{
    internal static async Task<IResult> Prioritize(FulfillmentRequest request, ShoppingSdkClient sdk, CancellationToken ct)
    {
        if (!request.IsValid()) return Results.BadRequest();

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(35));
        try
        {
            return Results.Ok(await sdk.Prioritize(request, deadline.Token));
        }
        catch (AgentUnavailableException)
        {
            return Results.Problem("Fulfillment guidance is temporarily unavailable.", statusCode: 503);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Results.Problem("Fulfillment guidance exceeded its deadline.", statusCode: 504);
        }
    }
}
