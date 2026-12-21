using System.Security.Cryptography;
using System.Text.Json;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Npgsql;
using Shop.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddOpenTelemetry().WithTracing(tracing => tracing.AddSource(MessageWorker.Instrumentation));
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("ordersdb")!));
if (builder.Configuration.GetValue<bool>("SupportAnalysis:WorkerOnly"))
{
    builder.Services.AddSingleton(_ => new HttpClient(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    })
    {
        BaseAddress = new Uri(builder.Configuration["SupportAnalysis:AgentUrl"]!),
        Timeout = TimeSpan.FromSeconds(40),
        MaxResponseContentBufferSize = 1024 * 1024
    });
    builder.Services.AddHostedService<SupportAnalysisWorker>();
    var worker = builder.Build();
    worker.MapDefaultEndpoints();
    worker.Run();
    return;
}
builder.Services.AddSingleton<CheckoutStorage>();
builder.Services.AddSingleton<SupportCaseStore>();
builder.Services.AddSingleton<CheckoutQuoteService>();
builder.Services.AddSingleton<OrderValidation>();
builder.Services.AddHostedService<OutboxRelay>();
builder.Services.AddHostedService<OrderWorkflow>();
builder.Services.AddHostedService<OrderValidationScheduler>();
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(builder.Configuration["BasketUrl"]!));
builder.Services.AddHttpClient("catalog", client => client.BaseAddress = new Uri(builder.Configuration["CatalogUrl"]!));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Authority = builder.Configuration["Identity:Authority"];
    options.Audience = "shop-api";
    options.MapInboundClaims = false;
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("order-operator", policy => policy.RequireAuthenticatedUser().RequireClaim("shop_role", "operator"))
    .AddPolicy("orders", policy => policy.RequireAuthenticatedUser()
    .RequireAssertion(context => !string.IsNullOrWhiteSpace(context.User.FindFirst("sub")?.Value) &&
        context.User.FindAll("scope").Any(claim =>
            claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("orders", StringComparer.Ordinal))));

var app = builder.Build();
await app.Services.GetRequiredService<CheckoutStorage>().Initialize(app.Lifetime.ApplicationStopping);
await app.Services.GetRequiredService<SupportCaseStore>().Initialize(app.Lifetime.ApplicationStopping);
app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultEndpoints();
var orders = app.MapGroup("/api/orders").RequireAuthorization("orders");
orders.MapGet("", async (HttpContext http, CheckoutStorage store, CancellationToken ct) =>
    Results.Ok(await store.List(Subject(http), ct)));
orders.MapGet("/{id:guid}", async (Guid id, HttpContext http, CheckoutStorage store, CancellationToken ct) =>
    await store.Find(Subject(http), id, ct) is { } order ? Results.Ok(order) : Results.NotFound());
orders.MapPost("/{id:guid}/cancel", async (Guid id, HttpContext http, CheckoutStorage store, CancellationToken ct) =>
    TransitionReply(await store.Cancel(Subject(http), id, ct)));
orders.MapGet("/{id:guid}/support-case", async (Guid id, HttpContext http, SupportCaseStore cases, CancellationToken ct) =>
    await cases.FindOwned(Subject(http), id, ct) is { } supportCase ? Results.Ok(supportCase) : Results.NotFound());
orders.MapPost("/{id:guid}/support-case", async (Guid id, HttpContext http, SupportCaseStore cases, CancellationToken ct) =>
    await cases.SubmitMissingShipment(Subject(http), id, ct) is { } supportCase
        ? Results.Ok(supportCase) : Results.NotFound());

var operations = app.MapGroup("/api/order-operations").RequireAuthorization("order-operator");
operations.MapGet("", async (CheckoutStorage store, CancellationToken ct) =>
    Results.Ok(await store.ListForShipping(ct)));
operations.MapPost("/{id:guid}/ship", async (Guid id, CheckoutStorage store, CancellationToken ct) =>
    TransitionReply(await store.Ship(id, ct)));

var support = app.MapGroup("/api/support-operations/cases").RequireAuthorization("order-operator");
support.MapGet("", async (SupportCaseStore cases, CancellationToken ct) => Results.Ok(await cases.ListOpen(ct)));
support.MapPost("/{id:guid}/resolve", async (Guid id, ResolveCase request, SupportCaseStore cases, CancellationToken ct) =>
{
    var resolution = request.Resolution?.Trim();
    return resolution is not { Length: >= 1 and <= 500 }
        ? Results.BadRequest() : TransitionReply(await cases.Resolve(id, resolution, ct));
});

orders.MapPost("/draft", async (HttpContext http, CheckoutQuoteService quotes, CancellationToken ct) =>
{
    var quote = await quotes.Read(Bearer(http), null, ct);
    return quote.Draft is not null ? Results.Ok(quote.Draft) : QuoteError(quote);
});

orders.MapPost("", async (CreateOrder request, HttpContext http, CheckoutStorage store, CheckoutQuoteService quotes,
    CancellationToken ct) =>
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

    var quote = await quotes.Read(Bearer(http), request.BasketVersion, ct);
    if (quote.Draft is not { } draft)
    {
        if (await store.FindRequest(owner, key, ct) is { } completed)
            return Reply(completed, hash);
        return QuoteError(quote);
    }

    var grace = app.Configuration.GetValue<int>("OrderWorkflow:GraceSeconds");
    return Reply(await store.Insert(owner, key, hash, draft.BasketVersion, shipping, draft.Lines, request.Decline, ct, grace), hash);
});
app.Run();

static string Subject(HttpContext http) => http.User.FindFirst("sub")!.Value;
static string Bearer(HttpContext http) => http.Request.Headers.Authorization.ToString();
static IResult QuoteError(QuoteOutcome result) => result.Forbidden
    ? Results.Forbid() : Results.Conflict(new { message = result.Message });
static IResult TransitionReply(TransitionResult result) => result switch
{
    TransitionResult.Changed => Results.NoContent(),
    TransitionResult.NotFound => Results.NotFound(),
    _ => Results.Conflict(new { message = "This action is unavailable in the current order state." })
};
static IResult Reply(CheckoutReceipt saved, string requestHash) => saved.RequestHash == requestHash
    ? Results.Accepted($"/api/orders/{saved.Id}", new { orderId = saved.Id, status = "Submitted" })
    : Results.Conflict(new { message = "This checkout key already belongs to a different request." });

sealed record CreateOrder(string BasketVersion, ShippingAddress? ShippingAddress, bool Decline = false);
sealed record ResolveCase(string? Resolution);
