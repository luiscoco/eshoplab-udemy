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
builder.Services.AddSingleton<IShoppingModel, FixtureShoppingModel>();
builder.Services.AddScoped<ShoppingAgent>();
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
app.MapPost("/api/v1/recommendations", async (ShoppingRequest request, ShoppingAgent agent, CancellationToken ct) =>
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
