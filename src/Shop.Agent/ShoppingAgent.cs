using System.Diagnostics;
using System.Text.Json;
using Shop.Agent.Contracts;

namespace Shop.Agent;

internal sealed class ShoppingAgent(ShoppingCatalog catalog, IShoppingModel model) : IShoppingRecommendations
{
    private const int MaxToolCalls = 9;
    private const bool HasDetailsTool = true;
    private static readonly ActivitySource Activities = new("Shop.Agent");

    public async Task<ShoppingReply> Recommend(ShoppingRequest request, CancellationToken ct)
    {
        using var activity = Activities.StartActivity("shopping.recommend");
        var session = model.Start(request, HasDetailsTool);
        var seen = new HashSet<Guid>();
        var verified = new Dictionary<Guid, CatalogPick>();
        var trace = new List<ToolTrace>();
        IReadOnlyList<ToolResult> previous = [];

        for (var turn = 1; turn <= MaxToolCalls + 1; turn++)
        {
            var step = await session.NextAsync(previous, ct);
            if (step.Calls.Length == 0)
            {
                var ids = step.ProductIds;
                if (ids.Length is < 1 or > 3 || ids.Distinct().Count() != ids.Length || ids.Any(id => !verified.ContainsKey(id)))
                    return Reply("no_match", request, session, turn, [], trace);
                var products = ids.Select(id => verified[id]).ToArray();
                return products.Sum(item => (long)item.PriceMinor) < request.BudgetMinor
                    ? Reply("matched", request, session, turn, products, trace)
                    : Reply("no_match", request, session, turn, [], trace);
            }
            if (trace.Count + step.Calls.Length > MaxToolCalls) break;

            var results = new List<ToolResult>(step.Calls.Length);
            foreach (var call in step.Calls)
            {
                var clock = Stopwatch.StartNew();
                using var toolActivity = Activities.StartActivity("shopping.tool");
                var (name, input, status, products) = await Execute(call, seen, verified, ct);
                toolActivity?.SetTag("shop.tool", name);
                toolActivity?.SetTag("shop.tool.status", status);
                toolActivity?.SetTag("shop.tool.matches", products.Length);
                trace.Add(new ToolTrace(name, input, products.Length, clock.ElapsedMilliseconds));
                results.Add(new ToolResult(call.Id, status, products));
            }
            previous = results;
        }
        return Reply("tool_limit", request, session, MaxToolCalls, [], trace);
    }

    private async Task<(string Name, string Input, string Status, CatalogPick[] Products)> Execute(ToolCall call,
        HashSet<Guid> seen, Dictionary<Guid, CatalogPick> verified, CancellationToken ct)
    {
        if (call.Name == "search_products" && TextArgument(call.Arguments, "query", 80) is { } query)
        {
            var matches = await catalog.SearchAsync(query, ct);
            foreach (var match in matches) seen.Add(match.Id);
            return (call.Name, query, "ok", matches);
        }
        if (call.Name == "get_product_details" && Guid.TryParseExact(TextArgument(call.Arguments, "id", 36), "D", out var id)
            && seen.Contains(id))
        {
            var item = await catalog.DetailsAsync(id, ct);
            if (item is null)
            {
                verified.Remove(id);
                return (call.Name, id.ToString("D"), "not_available", []);
            }
            verified[id] = item;
            return (call.Name, item.Name, "ok", [item]);
        }
        return ("Rejected tool", "Invalid tool or arguments", "invalid_tool_arguments", []);
    }

    private static string? TextArgument(JsonElement args, string name, int maximum) =>
        args.ValueKind == JsonValueKind.Object && args.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
        && value.GetString()?.Trim() is { Length: > 0 } text && text.Length <= maximum ? text : null;

    private static ShoppingReply Reply(string status, ShoppingRequest request, IShoppingSession session, int turns,
        CatalogPick[] products, List<ToolTrace> trace) => new(status, session.Provider, session.Model, turns,
            request.BudgetMinor, products.Sum(item => item.PriceMinor), products, trace.ToArray());
}
