using System.Security.Cryptography;
using System.Text.Json;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Npgsql;
using Shop.Basket.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(Fulfillment.Instrumentation))
    .WithMetrics(metrics => metrics.AddMeter(Fulfillment.Instrumentation));
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("ordersdb")!));
builder.Services.AddSingleton<CheckoutStorage>();
builder.Services.AddHostedService<OutboxRelay>();
builder.Services.AddSingleton<CatalogInventory>();
builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(_ =>
    StackExchange.Redis.ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("basket-cache")!));
builder.Services.AddHostedService<Fulfillment>();
builder.Services.AddHttpClient("receiver", client => client.BaseAddress = new Uri(builder.Configuration["Webhook:Receiver"]!));
builder.Services.AddHostedService<WebhookDispatch>();
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(builder.Configuration["BasketUrl"]!));
builder.Services.AddHttpClient("catalog", client => client.BaseAddress = new Uri(builder.Configuration["CatalogUrl"]!));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Authority = builder.Configuration["Identity:Authority"];
    options.Audience = "shop-api";
    options.MapInboundClaims = false;
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
});
builder.Services.AddAuthorizationBuilder().AddPolicy("orders", policy => policy.RequireAuthenticatedUser()
    .RequireAssertion(context => !string.IsNullOrWhiteSpace(context.User.FindFirst("sub")?.Value) &&
        context.User.FindAll("scope").Any(claim =>
            claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("orders", StringComparer.Ordinal))));

var app = builder.Build();
await app.Services.GetRequiredService<CheckoutStorage>().Initialize(app.Lifetime.ApplicationStopping);
app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultEndpoints();
var orders = app.MapGroup("/api/orders").RequireAuthorization("orders");
orders.MapGet("", async (HttpContext http, CheckoutStorage store, CancellationToken ct) =>
    Results.Ok(await store.List(Subject(http), ct)));
orders.MapGet("/{id:guid}", async (Guid id, HttpContext http, CheckoutStorage store, CancellationToken ct) =>
    await store.Find(Subject(http), id, ct) is { } order ? Results.Ok(order) : Results.NotFound());
orders.MapPost("/{id:guid}/cancel", async (Guid id, HttpContext http, CheckoutStorage store, CancellationToken ct) =>
    TransitionReply(await store.ChangeByRequest(Subject(http), id, OrderStatus.Cancelled, ct)));

// This exercise has no real shipping provider. Expose the simulator only in Development.
if (app.Environment.IsDevelopment())
{
    orders.MapPost("/{id:guid}/simulate-shipment", async (Guid id, HttpContext http, CheckoutStorage store, CancellationToken ct) =>
        TransitionReply(await store.ChangeByRequest(Subject(http), id, OrderStatus.Shipped, ct)));
}

orders.MapPost("", async (CreateOrder request, HttpContext http, CheckoutStorage store, GrpcChannel basket,
    IHttpClientFactory clients, CancellationToken ct) =>
{
    var shipping = request.ShippingAddress?.Normalize();
    if (!Guid.TryParse(http.Request.Headers["Idempotency-Key"], out var key) || key == Guid.Empty ||
        string.IsNullOrWhiteSpace(request.BasketVersion) || request.BasketVersion.Length > 80 ||
        shipping is null || request.Decline && !app.Environment.IsDevelopment())
        return Results.BadRequest(new { message = "A checkout key, basket version, and valid shipping address are required." });

    var owner = Subject(http);
    var hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
        new CreateOrder(request.BasketVersion, shipping, request.Decline))));
    if (await store.FindRequest(owner, key, ct) is { } previous)
        return Reply(previous, hash);

    BasketSnapshot snapshot;
    try
    {
        var headers = new Metadata { { "authorization", http.Request.Headers.Authorization.ToString() } };
        snapshot = await new Basket.BasketClient(basket).GetBasketAsync(new GetBasketRequest(), headers, cancellationToken: ct);
    }
    catch (RpcException error) when (error.StatusCode is StatusCode.Unauthenticated or StatusCode.PermissionDenied)
    {
        return Results.Forbid();
    }
    if (snapshot.Version != request.BasketVersion || snapshot.Lines.Count == 0)
    {
        if (await store.FindRequest(owner, key, ct) is { } completed)
            return Reply(completed, hash);
        return Results.Conflict(new { message = "Reload your basket before trying checkout again." });
    }

    using var catalog = clients.CreateClient("catalog");
    var quote = new List<OrderLine>();
    foreach (var line in snapshot.Lines)
    {
        using var response = await catalog.GetAsync($"/api/v1/products/{line.ProductId}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return Results.Conflict(new { message = "A basket product is no longer available." });
        response.EnsureSuccessStatusCode();
        var product = await response.Content.ReadFromJsonAsync<QuoteProduct>(ct);
        if (product is null || line.Quantity <= 0 || quote.Any(item => item.Currency != product.Currency))
            return Results.Conflict(new { message = "The basket cannot be quoted." });
        quote.Add(new OrderLine(product.Id, product.Name, line.Quantity, product.PriceMinor, product.Currency));
    }
    return Reply(await store.Insert(owner, key, hash, snapshot.Version, shipping, quote, request.Decline, ct), hash);
});
orders.MapPost("/webhook", async (HttpContext http, NpgsqlDataSource db, CancellationToken ct) =>
{
    if (!http.User.FindAll("scope").Any(claim => claim.Value.Split(' ').Contains("webhooks", StringComparer.Ordinal)))
        return Results.Forbid();
    await using var connection = await db.OpenConnectionAsync(ct);
    await using var subscribe = CheckoutStorage.Command(connection, null,
        "INSERT INTO shop_webhook_subscriptions(owner) VALUES($1) ON CONFLICT DO NOTHING", Subject(http));
    await subscribe.ExecuteNonQueryAsync(ct);
    return Results.Ok();
});
app.Run();

static string Subject(HttpContext http) => http.User.FindFirst("sub")!.Value;
static IResult TransitionReply(TransitionResult result) => result switch
{
    TransitionResult.Changed => Results.NoContent(),
    TransitionResult.NotFound => Results.NotFound(),
    _ => Results.Conflict(new { message = "This action is unavailable in the current order state." })
};
static IResult Reply(CheckoutReceipt saved, string requestHash) => saved.RequestHash == requestHash
    ? Results.Accepted($"/api/orders/{saved.Id}", new { orderId = saved.Id, status = "Submitted" })
    : Results.Conflict(new { message = "This checkout key already belongs to a different request." });

sealed record QuoteProduct(Guid Id, string Name, int PriceMinor, string Currency);
sealed record CreateOrder(string BasketVersion, ShippingAddress? ShippingAddress, bool Decline = false);
