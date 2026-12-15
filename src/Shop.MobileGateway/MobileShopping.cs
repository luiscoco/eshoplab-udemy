using Grpc.Core;
using System.Net.Http.Headers;
using Shop.Basket.Contracts;

internal static class MobileShopping
{
    public static void MapMobileShopping(this WebApplication app)
    {
        var routes = app.MapGroup("/mobile/v1").RequireAuthorization();
        routes.MapGet("/basket", (HttpContext http, Basket.BasketClient basket, CancellationToken ct) =>
            GetBasket(basket.GetBasketAsync(new GetBasketRequest(), Headers(http), cancellationToken: ct).ResponseAsync));
        routes.MapPut("/basket", (MobileBasket replacement, HttpContext http, Basket.BasketClient basket, CancellationToken ct) =>
        {
            if (replacement.Version is null || replacement.Version.Length > 80 || replacement.Lines is null ||
                replacement.Lines.Length > 100 || replacement.Lines.Any(line => line.ProductId == Guid.Empty || line.Quantity <= 0))
                return Task.FromResult(Results.BadRequest(new { message = "Send the current version and valid basket lines." }));
            var request = new ReplaceBasketRequest { ExpectedVersion = replacement.Version };
            request.Lines.AddRange(replacement.Lines.Select(line => new BasketLine
                { ProductId = line.ProductId.ToString(), Quantity = line.Quantity }));
            return GetBasket(basket.ReplaceBasketAsync(request, Headers(http), cancellationToken: ct).ResponseAsync);
        });
        routes.MapPost("/orders/draft", (HttpContext http, IHttpClientFactory clients, CancellationToken ct) =>
            Forward(http, clients, HttpMethod.Post, "/api/orders/draft", ct));
        routes.MapPost("/orders", (HttpContext http, IHttpClientFactory clients, CancellationToken ct) =>
            Forward(http, clients, HttpMethod.Post, "/api/orders", ct, forwardBody: true));
        routes.MapGet("/orders", (HttpContext http, IHttpClientFactory clients, CancellationToken ct) =>
            Forward(http, clients, HttpMethod.Get, "/api/orders", ct));
        routes.MapGet("/orders/{id:guid}", (Guid id, HttpContext http, IHttpClientFactory clients, CancellationToken ct) =>
            Forward(http, clients, HttpMethod.Get, $"/api/orders/{id}", ct));
    }

    private static Metadata Headers(HttpContext http) =>
        new() { { "authorization", http.Request.Headers.Authorization.ToString() } };

    private static async Task<IResult> GetBasket(Task<BasketSnapshot> pending)
    {
        try
        {
            var snapshot = await pending;
            return Results.Ok(new MobileBasket(snapshot.Version,
                snapshot.Lines.Select(item => new MobileLine(Guid.Parse(item.ProductId), item.Quantity)).ToArray()));
        }
        catch (RpcException error) when (error.StatusCode is StatusCode.Aborted or StatusCode.InvalidArgument
             or StatusCode.PermissionDenied or StatusCode.Unauthenticated)
        {
            return error.StatusCode switch
            {
                StatusCode.Aborted => Results.Conflict(new { message = "Reload the current basket version." }),
                StatusCode.InvalidArgument => Results.BadRequest(),
                StatusCode.Unauthenticated => Results.Unauthorized(),
                _ => Results.Forbid()
            };
        }
    }

    private static async Task<IResult> Forward(HttpContext http, IHttpClientFactory clients, HttpMethod method,
        string route, CancellationToken ct, bool forwardBody = false)
    {
        using var orders = clients.CreateClient("mobile-orders");
        using var request = new HttpRequestMessage(method, route);
        request.Headers.Authorization = AuthenticationHeaderValue.Parse(http.Request.Headers.Authorization.ToString());
        if (forwardBody)
        {
            if (!Guid.TryParse(http.Request.Headers["Idempotency-Key"], out var key)) return Results.BadRequest();
            if (!http.Request.HasJsonContentType()) return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            request.Headers.Add("Idempotency-Key", key.ToString());
            request.Content = new StreamContent(http.Request.Body);
            request.Content.Headers.ContentType = new("application/json");
        }
        using var response = await orders.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        return Results.Content(body, response.Content.Headers.ContentType?.ToString() ?? "application/json",
            statusCode: (int)response.StatusCode);
    }

    private sealed record MobileBasket(string? Version, MobileLine[]? Lines);
    private sealed record MobileLine(Guid ProductId, int Quantity);
}
