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
    public async Task<ShoppingReply> Recommend(ShoppingRequest request, CancellationToken ct)
    {
        try
        {
            using var response = await api.PostAsJsonAsync("/recommendations", request, ct);
            if (response.StatusCode == HttpStatusCode.GatewayTimeout)
                throw new OperationCanceledException("Agents SDK request exceeded its deadline.");
            if (!response.IsSuccessStatusCode)
                throw new AgentUnavailableException();

            var reply = await response.Content.ReadFromJsonAsync<ShoppingReply>(ct);
            return reply ?? throw new AgentUnavailableException();
        }
        catch (Exception error) when (error is JsonException or HttpRequestException)
        {
            throw new AgentUnavailableException();
        }
    }
}
