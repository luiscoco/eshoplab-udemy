using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Shop.Agent;
using Shop.Agent.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddHttpClient<ShoppingCatalog>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["CatalogUrl"] ?? "http://127.0.0.1:5181");
    client.Timeout = TimeSpan.FromSeconds(8);
});
var provider = builder.Configuration["Agent:Provider"] ?? "Fixture";
if (string.Equals(provider, "OpenAI", StringComparison.OrdinalIgnoreCase) ||
    string.Equals(provider, "OpenAiSdk", StringComparison.OrdinalIgnoreCase))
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
    builder.Services.AddSingleton<IShoppingRecommendations>(services =>
        new ShoppingSdkClient(services.GetRequiredKeyedService<HttpClient>("agents-sdk")));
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
app.MapPost("/api/v1/recommendations", async (ShoppingRequest request, IShoppingRecommendations agent, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 500 || request.BudgetMinor is < 100 or > 100_000)
        return Results.BadRequest(new { message = "Enter a question and a budget between 1 and 1000 EUR." });

    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
    deadline.CancelAfter(TimeSpan.FromSeconds(50));
    try { return Results.Ok(await agent.Recommend(request, deadline.Token)); }
    catch (AgentUnavailableException) { return Results.Problem("Shopping Assistant is temporarily unavailable.", statusCode: 503); }
    catch (HttpRequestException) { return Results.Problem("Shopping Assistant could not read the latest catalog.", statusCode: 503); }
    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
    { return Results.Problem("Shopping Assistant exceeded the request deadline.", statusCode: 504); }
}).RequireRateLimiting("recommendations");
app.Run();
