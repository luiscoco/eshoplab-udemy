using System.Text.Json;
using Grpc.Core;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Shop.Basket;
using Shop.Basket.Contracts;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(server => server.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Authority = builder.Configuration["Identity:Authority"];
    options.Audience = "shop-api";
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.MapInboundClaims = false;
});
builder.Services.AddAuthorizationBuilder().AddPolicy("basket", policy => policy
    .RequireAuthenticatedUser()
    .RequireAssertion(context => context.User.FindAll("scope").Any(claim =>
        claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("basket", StringComparer.Ordinal))));
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("basket-cache")!));
builder.Services.AddHostedService<BasketPaidWorker>();
var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapGrpcService<BasketService>().RequireAuthorization("basket");
app.MapGet("/health", () => Results.Ok());
app.Run();

sealed class BasketService(IConnectionMultiplexer redis) : Basket.BasketBase
{
    private static readonly string ReplaceScript = File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "Scripts", "replace-basket.lua"));

    private static RedisKey Key(ServerCallContext context)
    {
        var subject = context.GetHttpContext().User.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(subject))
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Missing shopper subject."));
        return $"basket:{subject}";
    }

    public override async Task<BasketSnapshot> GetBasket(GetBasketRequest request, ServerCallContext context)
    {
        var fields = await redis.GetDatabase().HashGetAsync(Key(context), ["version", "lines"]);
        var snapshot = new BasketSnapshot { Version = fields[0].ToString() };
        if (fields[1].HasValue)
            snapshot.Lines.AddRange(JsonSerializer.Deserialize<BasketLine[]>(fields[1].ToString())!);
        return snapshot;
    }

    public override async Task<BasketSnapshot> ReplaceBasket(ReplaceBasketRequest request, ServerCallContext context)
    {
        var key = Key(context);
        if (request.Lines.Any(line => !Guid.TryParse(line.ProductId, out _) || line.Quantity <= 0))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Use valid product IDs and positive quantities."));

        var version = Guid.NewGuid().ToString("N");
        var saved = await redis.GetDatabase().ScriptEvaluateAsync(ReplaceScript,
            [key], [request.ExpectedVersion, version, JsonSerializer.Serialize(request.Lines)]);
        if ((int)saved != 1)
            throw new RpcException(new Status(StatusCode.Aborted, "Refresh the basket version."));

        var snapshot = new BasketSnapshot { Version = version };
        snapshot.Lines.AddRange(request.Lines);
        return snapshot;
    }
}
