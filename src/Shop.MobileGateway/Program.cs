using Yarp.ReverseProxy.Configuration;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Shop.Basket.Contracts;

var builder = WebApplication.CreateBuilder(args);
var origin = builder.Configuration["CatalogUrl"] ?? throw new InvalidOperationException("Start the gateway through AppHost.");
var shoppingEnabled = builder.Configuration["Identity:Authority"] is { Length: > 0 };
if (shoppingEnabled)
{
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Identity:Authority"];
        options.Audience = "shop-api";
        options.MapInboundClaims = false;
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    });
    builder.Services.AddAuthorization();
    builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(builder.Configuration["BasketUrl"]!));
    builder.Services.AddSingleton(service => new Basket.BasketClient(service.GetRequiredService<GrpcChannel>()));
    builder.Services.AddHttpClient("mobile-orders", client => client.BaseAddress = new Uri(builder.Configuration["OrdersUrl"]!));
}
var paths = new[] { "/api/v1/products", "/api/v1/products/{id:guid}", "/api/v1/products/{id:guid}/image" };
var routes = paths.Select((path, index) => new RouteConfig
{
    RouteId = $"catalog-read-{index}", ClusterId = "catalog", Match = new RouteMatch { Path = path, Methods = ["GET"] }
}).ToArray();
var clusters = new[] { new ClusterConfig { ClusterId = "catalog",
    Destinations = new Dictionary<string, DestinationConfig> { ["catalog"] = new() { Address = origin.TrimEnd('/') + "/" } } } };
builder.Services.AddReverseProxy().LoadFromMemory(routes, clusters);
var app = builder.Build();
if (shoppingEnabled)
{
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapMobileShopping();
}
app.MapGet("/health", () => Results.Ok());
app.MapReverseProxy();
app.Run();
