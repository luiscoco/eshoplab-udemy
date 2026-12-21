using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Shop.Agent.Contracts;

namespace Shop.Storefront;

internal static class ShopOrderSupport
{
    public static void MapOrderSupport(this WebApplication app)
    {
        app.MapGet("/orders/{id:guid}/support", async (Guid id, HttpContext http, IHttpClientFactory clients,
            IAntiforgery anti, ShoppingAgentClient agent, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            var order = await ReadOwnedOrder(id, http, clients, ct);
            return order is null ? Results.NotFound() : Page(order, http, anti, agent.Enabled);
        }).RequireAuthorization();

        app.MapPost("/orders/{id:guid}/support", Explain).RequireAuthorization();
    }

    private static async Task<IResult> Explain(Guid id, HttpContext http, IAntiforgery anti,
        IHttpClientFactory clients, ShoppingAgentClient agent, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        await anti.ValidateRequestAsync(http);
        var order = await ReadOwnedOrder(id, http, clients, ct);
        if (order is null) return Results.NotFound();

        var form = await http.Request.ReadFormAsync(ct);
        var request = new OrderHelpRequest(order.Status, form["topic"].ToString());
        if (!request.IsValid()) return Results.BadRequest();
        if (!agent.Enabled) return Page(order, http, anti, canAsk: false);

        OrderHelpReply? guidance;
        try { guidance = await agent.Explain(request, ct); }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
            error is OperationCanceledException && !ct.IsCancellationRequested)
        {
            guidance = null;
        }

        OwnedOrder? current;
        try { current = await ReadOwnedOrder(id, http, clients, ct); }
        catch (Exception error) when (error is HttpRequestException or JsonException)
        {
            return Results.Problem("Order support could not refresh the order.", statusCode: 503);
        }
        if (current is null) return Results.NotFound();
        if (current.Status != order.Status)
            return Page(current, http, anti, canAsk: true, notice: "The order status changed during the request. The latest status is shown.");

        if (guidance is null || !request.Allows(guidance.Guidance) || guidance.ToolCalls != 1
            || guidance.ModelTurns is < 2 or > 3)
            return Page(current, http, anti, canAsk: true, notice: "Hosted guidance is unavailable. Use the verified status and order timeline.");

        return Page(current, http, anti, canAsk: true, guidance);
    }

    internal static async Task<OwnedOrder?> ReadOwnedOrder(Guid id, HttpContext http, IHttpClientFactory clients,
        CancellationToken ct)
    {
        using var orders = await ShopCheckout.OrdersClient(http, clients);
        using var response = await orders.GetAsync($"/api/orders/{id:D}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        var facts = await response.Content.ReadFromJsonAsync<OwnedOrder>(ct);
        return facts?.Id == id ? facts : null;
    }

    private static IResult Page(OwnedOrder order, HttpContext http, IAntiforgery anti, bool canAsk,
        OrderHelpReply? guidance = null, string? notice = null)
    {
        var form = canAsk ? $"""
            <form method="post" action="/orders/{order.Id:D}/support">
              {ShopBasket.HiddenToken(http, anti)}
              <button type="submit" class="shop-action" name="topic" value="status">Explain this status</button>
              <button type="submit" class="shop-action shop-secondary" name="topic" value="next_step">Show the next step</button>
            </form>
            """ : "";
        var advice = guidance is null ? "" : $"""
            <section aria-labelledby="order-guidance">
              <h2 id="order-guidance">Suggested next step</h2>
              <p>{ShopBasket.Encode(GuidanceText(guidance.Guidance))}</p>
              <p data-testid="order-support-provider">{ShopBasket.Encode(guidance.Provider)} · {ShopBasket.Encode(guidance.Model)}</p>
              <p data-testid="order-support-trace"><code>get_verified_order_status</code> · {guidance.ToolCalls} tool call · {guidance.ModelTurns} model turns</p>
            </section>
            """;
        var message = notice is null ? "" : $"<p class=\"shop-notice\" role=\"status\">{ShopBasket.Encode(notice)}</p>";
        return ShopIdentity.Page("Order support", $"""
        <h1>Order support</h1>
        <p>These details come from your order history.</p>
        <p class="shop-order-reference">Order ID <code>{order.Id:D}</code></p>
        <section class="shop-summary" aria-labelledby="verified-order-status">
          <h2 id="verified-order-status">Verified order status</h2>
          <p data-testid="order-support-status">{ShopBasket.Encode(ShopCheckout.DisplayStatus(order.Status))}</p>
        </section>
        {message}
        {advice}
        {form}
        {(order.Status == "Shipped" ? $"<p><a href=\"/orders/{order.Id:D}/case\">Report a missing shipment</a></p>" : "")}
        <p><a class="shop-action" href="/orders/{order.Id:D}">View order timeline</a></p>
        """);
    }

    private static string GuidanceText(string code) => code switch
    {
        "wait_for_dispatch" => "Your order is paid. Check the timeline for a shipping update.",
        "review_shipment" => "Your order is marked shipped. Review the timeline for the recorded shipment update.",
        "review_cancellation" => "Your order is cancelled. Open its details to review the recorded reason.",
        "wait_for_update" => "Your order is being processed. Check its timeline for the next update.",
        _ => "Open the order timeline to see the events recorded for this order."
    };

    internal sealed record OwnedOrder(Guid Id, string Status);
}
