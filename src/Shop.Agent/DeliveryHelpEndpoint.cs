using Shop.Agent.Contracts;

namespace Shop.Agent;

internal static class DeliveryHelpEndpoint
{
    internal static async Task<IResult> Explain(DeliveryHelpRequest request, ShoppingSdkClient sdk, CancellationToken ct)
    {
        if (!request.IsValid()) return Results.BadRequest();

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(35));
        try { return Results.Ok(await sdk.ExplainDelivery(request, deadline.Token)); }
        catch (AgentUnavailableException)
        {
            return Results.Problem("Delivery guidance is unavailable.", statusCode: 503);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Results.Problem("Delivery guidance exceeded its deadline.", statusCode: 504);
        }
    }
}
