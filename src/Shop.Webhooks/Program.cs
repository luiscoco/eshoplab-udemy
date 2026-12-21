using Microsoft.AspNetCore.Authentication.JwtBearer;
using Npgsql;
using Shop.Messaging;
using Shop.Webhooks;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddOpenTelemetry().WithTracing(tracing => tracing.AddSource(MessageWorker.Instrumentation));
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("webhooksdb")!));
builder.Services.AddSingleton<WebhookStore>();
builder.Services.AddSingleton<WebhookDestinations>();
// RabbitMQ delivery attempts are recorded in the store, so the HTTP client must send only once per attempt.
#pragma warning disable EXTEXP0001
builder.Services.AddHttpClient("receiver", client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
}).RemoveAllResilienceHandlers()
  .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
#pragma warning restore EXTEXP0001
builder.Services.AddHostedService<DeliveryWorker>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Authority = builder.Configuration["Identity:Authority"];
    options.Audience = "shop-api";
    options.MapInboundClaims = false;
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
});
builder.Services.AddAuthorizationBuilder().AddPolicy("webhooks", policy => policy.RequireAuthenticatedUser()
    .RequireAssertion(context => Guid.TryParse(context.User.FindFirst("sub")?.Value, out _) &&
        context.User.FindAll("scope").Any(claim => claim.Value.Split(' ').Contains("webhooks", StringComparer.Ordinal))));

var app = builder.Build();
await app.Services.GetRequiredService<WebhookStore>().Initialize(app.Lifetime.ApplicationStopping);
app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultEndpoints();
var api = app.MapGroup("/api/webhooks").RequireAuthorization("webhooks");
api.MapGet("", async (HttpContext http, WebhookStore store, WebhookDestinations destinations, CancellationToken ct) =>
    Results.Ok(new { subscriptions = await store.Find(Owner(http), ct), destinations = destinations.Keys }));
api.MapGet("/{subscriptionId:guid}/deliveries/{eventId:guid}", async (
    Guid subscriptionId, Guid eventId, HttpContext http, WebhookStore store, CancellationToken ct) =>
    await store.FindDelivery(Owner(http), subscriptionId, eventId, ct) is { } delivery
        ? Results.Ok(delivery) : Results.NotFound());
api.MapPost("", async (Registration input, HttpContext http, WebhookStore store, WebhookDestinations destinations,
    IHttpClientFactory clients, CancellationToken ct) =>
{
    if (input.DestinationKey is null || destinations.Find(input.DestinationKey) is not { } origin ||
        !WebhookDestinations.Supports(input.EventType))
        return Results.BadRequest(new { message = "Select a configured destination and event type." });
    using var receiver = clients.CreateClient("receiver");
    try
    {
        using var health = await receiver.GetAsync(new Uri(origin, "/health"), ct);
        if (!health.IsSuccessStatusCode)
            return Results.Problem("The configured callback receiver could not be verified.", statusCode: 503);
    }
    catch (HttpRequestException)
    {
        return Results.Problem("The configured callback receiver could not be reached.", statusCode: 503);
    }
    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
    {
        return Results.Problem("The configured callback receiver did not respond in time.", statusCode: 503);
    }
    var subscription = await store.Register(Owner(http), origin.GetLeftPart(UriPartial.Authority),
        input.DestinationKey, input.EventType!, ct);
    return Results.Created("/api/webhooks", subscription);
});
api.MapDelete("/{id:guid}", async (Guid id, HttpContext http, WebhookStore store, CancellationToken ct) =>
    await store.Remove(Owner(http), id, ct) ? Results.NoContent() : Results.NotFound());
app.Run();

static Guid Owner(HttpContext http) => Guid.Parse(http.User.FindFirst("sub")!.Value);
internal sealed record Registration(string? DestinationKey, string? EventType);
