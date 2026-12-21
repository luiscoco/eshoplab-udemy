using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Shop.Agent;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddHttpClient<ShoppingCatalog>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["CatalogUrl"] ?? "http://127.0.0.1:5181");
    client.Timeout = TimeSpan.FromSeconds(8);
});
var provider = builder.Configuration["Agent:Provider"] ?? "Fixture";
var hosted = string.Equals(provider, "OpenAI", StringComparison.OrdinalIgnoreCase) ||
    string.Equals(provider, "OpenAiSdk", StringComparison.OrdinalIgnoreCase);
if (hosted)
{
    // This POST can start a billed run. Keep it outside the default retry pipeline.
    builder.Services.AddKeyedSingleton<HttpClient>("agents-sdk", (_, _) => new HttpClient(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(10),
    })
    {
        BaseAddress = new Uri(builder.Configuration["Agent:SdkUrl"] ?? "http://127.0.0.1:5195"),
        Timeout = TimeSpan.FromSeconds(48),
        MaxResponseContentBufferSize = 1024 * 1024,
    });
    builder.Services.AddSingleton(services =>
        new ShoppingSdkClient(services.GetRequiredKeyedService<HttpClient>("agents-sdk")));
    builder.Services.AddSingleton<IShoppingRecommendations>(services => services.GetRequiredService<ShoppingSdkClient>());
}
else if (string.Equals(provider, "Fixture", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IShoppingModel, FixtureShoppingModel>();
    builder.Services.AddScoped<IShoppingRecommendations, ShoppingAgent>();
}
else throw new InvalidOperationException("Choose the Fixture or OpenAiSdk provider.");
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("recommendations", limit =>
    {
        limit.Window = TimeSpan.FromMinutes(1);
        limit.PermitLimit = 12;
        limit.QueueLimit = 0;
        limit.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
});

var app = builder.Build();
app.UseRateLimiter();
app.MapDefaultEndpoints();
app.MapPost("/api/v1/recommendations", ShoppingEndpoint.Recommend)
    .RequireRateLimiting("recommendations");
if (hosted)
{
    app.MapPost("/api/v1/order-help", OrderHelpEndpoint.Explain)
        .RequireRateLimiting("recommendations");
    app.MapPost("/api/v1/fulfillment-triage", FulfillmentEndpoint.Prioritize)
        .RequireRateLimiting("recommendations");
    app.MapPost("/api/v1/compare-products", ProductComparisonEndpoint.Compare)
        .RequireRateLimiting("recommendations");
    app.MapPost("/api/v1/delivery-help", DeliveryHelpEndpoint.Explain)
        .RequireRateLimiting("recommendations");
    app.MapPost("/api/v1/shopping-goal/change", ShoppingGoalEndpoint.Propose)
        .RequireRateLimiting("recommendations");
}
app.Run();
