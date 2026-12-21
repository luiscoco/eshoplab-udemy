using System.Net;
using System.Text.Json;
using Shop.Agent.Contracts;

namespace Shop.Agent;

internal interface IShoppingRecommendations
{
    Task<ShoppingReply> Recommend(ShoppingRequest request, CancellationToken ct);
}

internal sealed class ShoppingSdkClient(HttpClient api) : IShoppingRecommendations
{
    public Task<ShoppingReply> Recommend(ShoppingRequest request, CancellationToken ct) =>
        Run<ShoppingReply>("/recommendations", request, ct);

    public Task<OrderHelpReply> Explain(OrderHelpRequest request, CancellationToken ct) =>
        Run<OrderHelpReply>("/order-help", request, ct);

    public Task<FulfillmentReply> Prioritize(FulfillmentRequest request, CancellationToken ct) =>
        Run<FulfillmentReply>("/fulfillment-triage", request, ct);

    public Task<ComparisonReply> Compare(ComparisonRequest request, CancellationToken ct) =>
        Run<ComparisonReply>("/compare-products", request, ct);

    public Task<DeliveryHelpReply> ExplainDelivery(DeliveryHelpRequest request, CancellationToken ct) =>
        Run<DeliveryHelpReply>("/delivery-help", request, ct);

    public Task<ShoppingGoalChangeReply> ProposeGoalChange(ShoppingGoalChangeRequest request, CancellationToken ct) =>
        Run<ShoppingGoalChangeReply>("/shopping-goal/change", request, ct);

    private async Task<TReply> Run<TReply>(string path, object request, CancellationToken ct) where TReply : class
    {
        try
        {
            using var response = await api.PostAsJsonAsync(path, request, ct);
            if (response.StatusCode == HttpStatusCode.GatewayTimeout)
                throw new OperationCanceledException("Agents SDK request exceeded its deadline.");
            if (!response.IsSuccessStatusCode)
                throw new AgentUnavailableException();

            var reply = await response.Content.ReadFromJsonAsync<TReply>(ct);
            return reply ?? throw new AgentUnavailableException();
        }
        catch (Exception error) when (error is JsonException or HttpRequestException)
        {
            throw new AgentUnavailableException();
        }
    }
}
