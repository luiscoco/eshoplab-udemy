using System.Text.Json;
using Shop.Agent.Contracts;

namespace Shop.Agent;

internal interface IShoppingModel
{
    IShoppingSession Start(ShoppingRequest request, bool hasDetailsTool);
}

internal interface IShoppingSession
{
    string Provider { get; }
    string Model { get; }
    Task<ModelStep> NextAsync(IReadOnlyList<ToolResult> results, CancellationToken ct);
}

internal sealed record ModelStep(ToolCall[] Calls, Guid[] ProductIds);
internal sealed record ToolCall(string Id, string Name, JsonElement Arguments);
internal sealed record ToolResult(string Id, string Status, CatalogPick[] Products);
internal sealed class AgentUnavailableException : Exception;
