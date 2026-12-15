using Grpc.Core;
using Grpc.Net.Client;
using Shop.Basket.Contracts;

internal sealed class CheckoutQuoteService(GrpcChannel basket, IHttpClientFactory clients)
{
    public async Task<QuoteOutcome> Read(string bearer, string? expectedVersion, CancellationToken ct)
    {
        BasketSnapshot snapshot;
        try
        {
            var headers = new Metadata { { "authorization", bearer } };
            snapshot = await new Basket.BasketClient(basket).GetBasketAsync(new GetBasketRequest(), headers, cancellationToken: ct);
        }
        catch (RpcException error) when (error.StatusCode is StatusCode.Unauthenticated or StatusCode.PermissionDenied)
        {
            return new(null, true, "Sign in to read this basket.");
        }
        if (snapshot.Lines.Count == 0 || (expectedVersion is not null && snapshot.Version != expectedVersion))
            return new(null, false, "Reload your basket before trying checkout again.");
        var ids = new List<Guid>();
        foreach (var line in snapshot.Lines)
        {
            if (!Guid.TryParse(line.ProductId, out var id) || line.Quantity <= 0)
                return new(null, false, "The basket cannot be quoted.");
            ids.Add(id);
        }
        using var catalog = clients.CreateClient("catalog");
        using var response = await catalog.PostAsJsonAsync("/api/v1/products/batch", new { ids = ids.Distinct().ToArray() }, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            return new(null, false, "The basket cannot be quoted.");
        response.EnsureSuccessStatusCode();
        var batch = await response.Content.ReadFromJsonAsync<QuoteBatch>(ct);
        if (batch is null || batch.MissingIds.Length != 0)
            return new(null, false, "A basket product is no longer available.");
        var products = batch.Items.ToDictionary(item => item.Id);
        var quote = new List<OrderLine>();
        for (var index = 0; index < ids.Count; index++)
        {
            if (!products.TryGetValue(ids[index], out var product) || quote.Any(item => item.Currency != product.Currency))
                return new(null, false, "The basket cannot be quoted.");
            quote.Add(new OrderLine(product.Id, product.Name, snapshot.Lines[index].Quantity, product.PriceMinor, product.Currency));
        }
        return new(new CheckoutDraft(snapshot.Version, quote), false, null);
    }

    private sealed record QuoteProduct(Guid Id, string Name, int PriceMinor, string Currency);
    private sealed record QuoteBatch(QuoteProduct[] Items, Guid[] MissingIds);
}

internal sealed record QuoteOutcome(CheckoutDraft? Draft, bool Forbidden, string? Message);
internal sealed record CheckoutDraft(string BasketVersion, List<OrderLine> Lines)
{
    public long TotalMinor => Lines.Sum(item => item.Quantity * (long)item.PriceMinor);
}
