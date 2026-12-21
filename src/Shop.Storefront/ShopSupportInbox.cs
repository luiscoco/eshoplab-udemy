using System.Net;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;

namespace Shop.Storefront;

internal static class ShopSupportInbox
{
    internal static void MapSupportInbox(this WebApplication app)
    {
        var inbox = app.MapGroup("/operator/support").RequireAuthorization("operator");
        inbox.MapGet("", async (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            using var orders = await ShopCheckout.OrdersClient(http, clients);
            var cases = await orders.GetFromJsonAsync<InboxCase[]>("/api/support-operations/cases", ct) ?? [];
            var body = new StringBuilder("""<h1>Support inbox</h1><p><a href="/operator/support">Refresh inbox</a></p>""");
            if (cases.Length == 0) body.Append("<p>No open support cases.</p>");
            foreach (var entry in cases)
            {
                var item = entry.Case;
                body.Append($"""
                    <section data-case="{item.Id:D}" class="shop-summary">
                        <h2>Missing shipment</h2>
                        <p>Case <code>{item.Id:D}</code></p>
                        <p>Order <code>{item.OrderId:D}</code> · {ShopBasket.Encode(item.OrderStatus)} at submission</p>
                        {AnalysisPanel(entry.Analysis)}
                        <form method="post" action="/operator/support/{item.Id:D}/resolve">
                            {ShopBasket.HiddenToken(http, anti)}
                            <label for="resolution-{item.Id:D}">Resolution for the shopper</label>
                            <textarea id="resolution-{item.Id:D}" name="resolution" rows="3" maxlength="500" required></textarea>
                            <button class="shop-action" type="submit">Resolve support case</button>
                        </form>
                    </section>
                    """);
            }
            return ShopIdentity.Page("Support inbox", body.ToString(), wide: true);
        });

        inbox.MapPost("/{id:guid}/resolve", async (Guid id, HttpContext http, IHttpClientFactory clients,
            IAntiforgery anti, CancellationToken ct) =>
        {
            await anti.ValidateRequestAsync(http);
            var resolution = (await http.Request.ReadFormAsync(ct))["resolution"].ToString().Trim();
            if (resolution.Length is < 1 or > 500)
                return ShopBasket.HtmlConflict("Enter a resolution of up to 500 characters.", "/operator/support");
            using var orders = await ShopCheckout.OrdersClient(http, clients);
            using var reply = await orders.PostAsJsonAsync($"/api/support-operations/cases/{id:D}/resolve", new { resolution }, ct);
            if (reply.StatusCode == HttpStatusCode.Conflict)
                return ShopBasket.HtmlConflict("This case has already been resolved. Refresh the inbox.", "/operator/support");
            if (reply.StatusCode == HttpStatusCode.NotFound) return Results.NotFound();
            reply.EnsureSuccessStatusCode();
            return Results.Redirect("/operator/support");
        });
    }

    private static string AnalysisPanel(Analysis? item)
    {
        if (item is null) return "";
        var detail = item switch
        {
            { State: "Completed", Guidance: "review_shipment" } => $"""
                <p data-testid="analysis-guidance">Review the dispatch and delivery evidence.</p>
                <p data-testid="analysis-provider">{ShopBasket.Encode(item.Provider ?? "")} · {ShopBasket.Encode(item.Model ?? "")}</p>
                <p data-testid="analysis-tool-count">{item.ToolCalls} verified status tool call</p>
                """,
            { State: "Failed" } => "<p>The analysis reached its attempt limit. Continue reviewing the case.</p>",
            _ => ""
        };
        return $"""
            <section aria-label="Background analysis">
                <h3>Background analysis</h3>
                <p data-testid="analysis-state">{ShopBasket.Encode(item.State)}</p>
                <p data-testid="analysis-attempts">Attempts: {item.Attempts}</p>
                {detail}
            </section>
            """;
    }

    private sealed record InboxCase(ShopSupportCases.SupportCase Case, Analysis? Analysis);
    private sealed record Analysis(string State, int Attempts, string? Guidance, string? Provider, string? Model, int? ToolCalls);
}
