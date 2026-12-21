using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Shop.Agent.Contracts;

namespace Shop.Storefront;

internal static class ShopFulfillmentReview
{
    private const int CandidateLimit = 8;

    internal static void Map(RouteGroupBuilder operations)
    {
        operations.MapGet("/triage", async (HttpContext http, IHttpClientFactory clients,
            IAntiforgery anti, ShoppingAgentClient agent, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return Page(await ReadQueue(http, clients, ct), http, anti, agent.Enabled);
        });
        operations.MapPost("/triage", Prioritize);
    }

    private static async Task<IResult> Prioritize(HttpContext http, IHttpClientFactory clients,
        IAntiforgery anti, ShoppingAgentClient agent, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        await anti.ValidateRequestAsync(http);
        var goal = (await http.Request.ReadFormAsync(ct))["goal"].ToString();
        if (goal is not ("oldest" or "fewest_units")) return Results.BadRequest();

        var candidates = await ReadQueue(http, clients, ct);
        if (!agent.Enabled || candidates.Length == 0) return Page(candidates, http, anti, agent.Enabled);

        var request = new FulfillmentRequest(goal,
            candidates.Select(candidate => new FulfillmentCandidate(candidate.Position, candidate.ItemCount)).ToArray());
        FulfillmentReply? reply;
        try { reply = await agent.Prioritize(request, ct); }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
            error is OperationCanceledException && !ct.IsCancellationRequested)
        {
            reply = null;
        }

        Candidate[] current;
        try { current = await ReadQueue(http, clients, ct); }
        catch (Exception error) when (error is HttpRequestException or JsonException)
        {
            return Results.Problem("The paid queue could not be refreshed.", statusCode: 503);
        }
        if (!candidates.SequenceEqual(current))
            return Page(current, http, anti, true, notice: "The paid queue changed. Review the current orders and try again.");
        if (reply is not { Provider: "OpenAI Agents SDK", ToolCalls: 1, ModelTurns: >= 2 and <= 3 }
            || reply.Position != request.ExpectedPosition())
            return Page(current, http, anti, true, notice: "Hosted guidance is unavailable. Use the paid queue below.");

        return Page(current, http, anti, true, reply, goal);
    }

    private static async Task<Candidate[]> ReadQueue(HttpContext http, IHttpClientFactory clients, CancellationToken ct)
    {
        using var orders = await ShopCheckout.OrdersClient(http, clients);
        var queue = await orders.GetFromJsonAsync<ReadyOrder[]>("/api/order-operations", ct) ?? [];
        return queue.Take(CandidateLimit)
            .Select((order, index) => new Candidate(order.Id, index + 1, order.Lines.Sum(line => line.Quantity)))
            .ToArray();
    }

    private static IResult Page(Candidate[] candidates, HttpContext http, IAntiforgery anti, bool canAsk,
        FulfillmentReply? reply = null, string? goal = null, string? notice = null)
    {
        var body = new StringBuilder("""
            <h1>Fulfillment review</h1>
            <p>Review up to eight paid orders, oldest first.</p>
            <p><a href="/operator/orders">Open shipping queue</a></p>
            """);
        if (notice is not null)
            body.Append($"<p role=\"status\">{HtmlEncoder.Default.Encode(notice)}</p>");
        if (reply is not null)
        {
            var candidate = candidates[reply.Position - 1];
            var rule = goal == "oldest" ? "Oldest paid order" : "Fewest units, then oldest";
            body.Append($"""
                <h2>Suggested order</h2>
                <p data-testid="fulfillment-selection">Queue position {reply.Position} · {Units(candidate.ItemCount)}</p>
                <p>Priority rule applied: {rule}</p>
                <p data-testid="fulfillment-provider">OpenAI Agents SDK · {HtmlEncoder.Default.Encode(reply.Model)}</p>
                <p data-testid="fulfillment-trace">get_fulfillment_candidates · {reply.ToolCalls} tool call · {reply.ModelTurns} model turns</p>
                <p><a href="/operator/orders#ship-{candidate.OrderId}">Review this order in the shipping queue</a></p>
                """);
        }
        if (canAsk && candidates.Length > 0)
            body.Append($"""
                <form method="post" action="/operator/orders/triage">
                    {ShopBasket.HiddenToken(http, anti)}
                    <label for="fulfillment-goal">Priority rule</label>
                    <select id="fulfillment-goal" name="goal">
                        <option value="oldest"{(goal == "oldest" ? " selected" : "")}>Oldest paid order</option>
                        <option value="fewest_units"{(goal == "fewest_units" ? " selected" : "")}>Fewest units, then oldest</option>
                    </select>
                    <button class="shop-action" type="submit">Suggest an order</button>
                </form>
                """);
        if (candidates.Length == 0) body.Append("<p>No paid orders are waiting for shipment.</p>");
        else
        {
            body.Append("<h2>Paid orders</h2><ol>");
            foreach (var candidate in candidates)
                body.Append($"""
                    <li data-testid="fulfillment-candidate" data-order="{candidate.OrderId}">
                        <strong>Queue position {candidate.Position}</strong>
                        <span> · {Units(candidate.ItemCount)}</span>
                        <span> · Order <code>{candidate.OrderId}</code></span>
                    </li>
                    """);
            body.Append("</ol>");
        }
        return ShopIdentity.Page("Fulfillment review", body.ToString());
    }

    private sealed record ReadyOrder(Guid Id, ReadyLine[] Lines);
    private sealed record ReadyLine(int Quantity);
    private sealed record Candidate(Guid OrderId, int Position, int ItemCount);

    private static string Units(int count) => count == 1 ? "1 unit" : $"{count} units";
}
