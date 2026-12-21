using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Shop.Agent.Contracts;

namespace Shop.Storefront;

internal static class ShopSupportCases
{
    internal static void MapSupportCases(this WebApplication app)
    {
        var routes = app.MapGroup("/orders/{id:guid}/case").RequireAuthorization();
        routes.MapGet("", Open);
        routes.MapPost("/draft", Draft);
        routes.MapPost("/submit", Submit);
    }

    private static async Task<IResult> Open(Guid id, HttpContext http, IHttpClientFactory clients,
        IAntiforgery anti, ShoppingAgentClient agent, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        var order = await ShopOrderSupport.ReadOwnedOrder(id, http, clients, ct);
        if (order is null) return Results.NotFound();
        if (order.Status != "Shipped") return NotShipped(id);
        using var orders = await ShopCheckout.OrdersClient(http, clients);
        using var response = await orders.GetAsync($"/api/orders/{id:D}/support-case", ct);
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            response.EnsureSuccessStatusCode();
            return CasePage(await response.Content.ReadFromJsonAsync<SupportCase>(ct)
                ?? throw new JsonException("Orders returned no support case."));
        }
        return Page(id, http, anti, agent.Enabled);
    }

    private static async Task<IResult> Draft(Guid id, HttpContext http, IHttpClientFactory clients,
        IAntiforgery anti, ShoppingAgentClient agent, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        await anti.ValidateRequestAsync(http);
        var order = await ShopOrderSupport.ReadOwnedOrder(id, http, clients, ct);
        if (order is null) return Results.NotFound();
        if (order.Status != "Shipped") return NotShipped(id);

        OrderHelpReply? evidence = null;
        if (agent.Enabled)
        {
            try
            {
                var result = await agent.Explain(new OrderHelpRequest(order.Status, "next_step"), ct);
                if (result is { Provider: "OpenAI Agents SDK", Guidance: "review_shipment",
                                ToolCalls: 1, ModelTurns: >= 2 and <= 3 })
                    evidence = result;
            }
            catch (Exception error) when (error is JsonException or HttpRequestException ||
                error is OperationCanceledException && !ct.IsCancellationRequested)
            {
                // The verified order can still be used to prepare a draft.
            }
        }
        return Page(id, http, anti, agent.Enabled, reviewed: true, evidence: evidence);
    }

    private static async Task<IResult> Submit(Guid id, HttpContext http, IHttpClientFactory clients,
        IAntiforgery anti, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        await anti.ValidateRequestAsync(http);
        using var orders = await ShopCheckout.OrdersClient(http, clients);
        using var response = await orders.PostAsync($"/api/orders/{id:D}/support-case", null, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return Results.NotFound();
        response.EnsureSuccessStatusCode();
        return Results.Redirect($"/orders/{id:D}/case");
    }

    private static IResult NotShipped(Guid id) =>
        ShopBasket.HtmlConflict("A shipment report is available when the order is marked shipped.", $"/orders/{id:D}/support");

    private static IResult Page(Guid id, HttpContext http, IAntiforgery anti, bool hosted,
        bool reviewed = false, OrderHelpReply? evidence = null)
    {
        var path = $"/orders/{id:D}/case";
        var source = evidence is null ? "Verified Orders record" :
            $"OpenAI Agents SDK · {ShopBasket.Encode(evidence.Model)}";
        var trace = evidence is null ? "" :
            $"<p data-testid=\"case-trace\">get_verified_order_status · {evidence.ToolCalls} tool call · {evidence.ModelTurns} model turns</p>";
        var draft = reviewed ? $"""
            <section aria-labelledby="case-draft">
                <h2 id="case-draft">Review support case draft</h2>
                <p>The shopper reports a missing shipment. Orders records this order as shipped.</p>
                <p>Request a human review of the dispatch record.</p>
                <p data-testid="case-provider">{source}</p>
                {trace}
                <form method="post" action="{path}/submit">
                    {ShopBasket.HiddenToken(http, anti)}
                    <button class="shop-action" type="submit">Submit support case</button>
                </form>
            </section>
            """ : $"""
            <form method="post" action="{path}/draft">
                {ShopBasket.HiddenToken(http, anti)}
                <button class="shop-action" type="submit">{(hosted ? "Draft support case" : "Review case details")}</button>
            </form>
            """;

        return ShopIdentity.Page("Missing shipment report", $"""
            <h1>Missing shipment report</h1>
            <p>Order <code>{id:D}</code></p>
            <p data-testid="case-order-status">Verified order status: Shipped</p>
            {draft}
            <p><a href="/orders/{id:D}/support">Back to order support</a></p>
            """, wide: true);
    }

    private static IResult CasePage(SupportCase item)
    {
        var status = item.Resolution is null ? "Open" : "Resolved";
        var resolution = item.Resolution is null ? "" : $"""
            <h2>Operator resolution</h2><p data-testid="case-resolution">{ShopBasket.Encode(item.Resolution)}</p>
            """;
        return ShopIdentity.Page("Shipment support case", $"""
            <h1>Shipment support case</h1>
            <p>Case <code data-testid="case-id">{item.Id:D}</code></p>
            <p data-testid="case-state">{status}</p>
            <p>Reported issue: Missing shipment</p>
            <p data-testid="case-order-status">Verified order status at submission: {ShopBasket.Encode(item.OrderStatus)}</p>
            {resolution}
            <p><a href="/orders/{item.OrderId:D}">View order timeline</a></p>
            """, wide: true);
    }

    internal sealed record SupportCase(Guid Id, Guid OrderId, string OrderStatus, string? Resolution);
}
