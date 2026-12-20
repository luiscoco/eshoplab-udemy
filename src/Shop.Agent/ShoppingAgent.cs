using System.Diagnostics;
using System.Text.Json;
using Shop.Agent.Contracts;

namespace Shop.Agent;

internal sealed class ShoppingAgent(ShoppingCatalog catalog, IShoppingModel model)
{
    private const int MaxToolCalls = 9;
    private const bool HasDetailsTool = false;
    private static readonly ActivitySource Activities = new("Shop.Agent");

    public async Task<ShoppingReply> Recommend(ShoppingRequest request, CancellationToken ct)
    {
        using var activity = Activities.StartActivity("shopping.recommend");
        var session = model.Start(request, HasDetailsTool);
        var seen = new Dictionary<Guid, CatalogPick>();
        var trace = new List<ToolTrace>();
        IReadOnlyList<ToolResult> previous = [];

        for (var turn = 1; turn <= MaxToolCalls + 1; turn++)
        {
            var step = await session.NextAsync(previous, ct);
            if (step.Calls.Length == 0)
            {
                var ids = step.ProductIds;
                if (ids.Length is < 1 or > 3 || ids.Distinct().Count() != ids.Length || ids.Any(id => !seen.ContainsKey(id)))
                    return Reply("no_match", request, session, turn, [], trace);
                var products = ids.Select(id => seen[id]).ToArray();
                return products.Sum(item => (long)item.PriceMinor) <= request.BudgetMinor
                    ? Reply("matched", request, session, turn, products, trace)
                    : Reply("no_match", request, session, turn, [], trace);
            }
            if (trace.Count + step.Calls.Length > MaxToolCalls) break;

            var results = new List<ToolResult>(step.Calls.Length);
            foreach (var call in step.Calls)
            {
                var clock = Stopwatch.StartNew();
                var query = TextArgument(call.Arguments, "query", 80);
                var products = call.Name == "search_products" && query is not null
                    ? await catalog.SearchAsync(query, ct) : [];
                foreach (var product in products) seen[product.Id] = product;
                var valid = call.Name == "search_products" && query is not null;
                trace.Add(new ToolTrace(valid ? call.Name : "Rejected tool", valid ? query! : "Invalid tool or arguments", products.Length, clock.ElapsedMilliseconds));
                results.Add(new ToolResult(call.Id, valid ? "ok" : "invalid_tool_arguments", products));
            }
            previous = results;
        }
        return Reply("tool_limit", request, session, MaxToolCalls, [], trace);
    }

    private static string? TextArgument(JsonElement args, string name, int maximum) =>
        args.ValueKind == JsonValueKind.Object && args.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
        && value.GetString()?.Trim() is { Length: > 0 } text && text.Length <= maximum ? text : null;

    private static ShoppingReply Reply(string status, ShoppingRequest request, IShoppingSession session, int turns,
        CatalogPick[] products, List<ToolTrace> trace) => new(status, session.Provider, session.Model, turns,
            request.BudgetMinor, products.Sum(item => item.PriceMinor), products, trace.ToArray());
}
