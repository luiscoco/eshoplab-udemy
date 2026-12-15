using Yarp.ReverseProxy.Configuration;

var builder = WebApplication.CreateBuilder(args);
var origin = builder.Configuration["CatalogUrl"] ?? throw new InvalidOperationException("Start the gateway through AppHost.");
var paths = new[] { "/api/v1/products", "/api/v1/products/{id:guid}", "/api/v1/products/{id:guid}/image" };
var routes = paths.Select((path, index) => new RouteConfig
{
    RouteId = $"catalog-read-{index}", ClusterId = "catalog", Match = new RouteMatch { Path = path, Methods = ["GET"] }
}).ToArray();
var clusters = new[] { new ClusterConfig { ClusterId = "catalog",
    Destinations = new Dictionary<string, DestinationConfig> { ["catalog"] = new() { Address = origin.TrimEnd('/') + "/" } } } };
builder.Services.AddReverseProxy().LoadFromMemory(routes, clusters);
var app = builder.Build();
app.MapGet("/health", () => Results.Ok());
app.MapReverseProxy();
app.Run();
