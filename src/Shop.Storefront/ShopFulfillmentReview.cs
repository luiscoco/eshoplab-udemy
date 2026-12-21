using System.Text;

namespace Shop.Storefront;

internal static class ShopFulfillmentReview
{
    private const int CandidateLimit = 8;

    internal static void Map(RouteGroupBuilder operations) =>
        operations.MapGet("/triage", async (HttpContext http, IHttpClientFactory clients, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return Page(await ReadQueue(http, clients, ct));
        });

    private static async Task<Candidate[]> ReadQueue(HttpContext http, IHttpClientFactory clients, CancellationToken ct)
    {
        using var orders = await ShopCheckout.OrdersClient(http, clients);
        var queue = await orders.GetFromJsonAsync<ReadyOrder[]>("/api/order-operations", ct) ?? [];
        return queue.Take(CandidateLimit)
            .Select((order, index) => new Candidate(order.Id, index + 1, order.Lines.Sum(line => line.Quantity)))
            .ToArray();
    }

    private static IResult Page(Candidate[] candidates)
    {
        var body = new StringBuilder("""
            <h1>Fulfillment review</h1>
            <p>Review up to eight paid orders, oldest first.</p>
            <p><a href="/operator/orders">Open shipping queue</a></p>
            """);
        if (candidates.Length == 0) body.Append("<p>No paid orders are waiting for shipment.</p>");
        else
        {
            body.Append("<h2>Paid orders</h2><ol>");
            foreach (var candidate in candidates)
                body.Append($"""
                    <li data-testid="fulfillment-candidate" data-order="{candidate.OrderId}">
                        <strong>Queue position {candidate.Position}</strong>
                        <span> · {candidate.ItemCount} units</span>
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
}
