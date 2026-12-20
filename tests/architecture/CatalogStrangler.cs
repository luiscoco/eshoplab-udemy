internal static class CatalogStrangler
{
    public static async Task Run()
    {
        await using var catalog = await GatewayWorkshop.Start(canary: false);
        using var list = await catalog.Client.GetAsync("/catalog/items");
        using var detail = await catalog.Client.GetAsync("/catalog/items/canyon-mug");
        var product = await detail.Content.ReadFromJsonAsync<GatewayWorkshop.Product>();
        Lab.Check(list.IsSuccessStatusCode && GatewayWorkshop.Backend(list) == "legacy"
            && detail.IsSuccessStatusCode && GatewayWorkshop.Backend(detail) == "candidate"
            && product is { Id: "canyon-mug", Name: "Canyon Mug", Price: 14.90m }, "Route or product contract changed.");
        Console.WriteLine("GET /catalog/items -> legacy, HTTP 200");
        Console.WriteLine("GET /catalog/items/canyon-mug -> replacement, HTTP 200");
        Console.WriteLine($"Same external product contract: {product!.Name}, {product.Price:F2} EUR");
    }
}

internal sealed class GatewayWorkshop : IAsyncDisposable
{
    public sealed record Product(string Id, string Name, decimal Price);
    private readonly WebApplication _legacy;
    private readonly WebApplication _candidate;
    private readonly WebApplication _gateway;
    private int _exposure;
    private bool _candidateUnavailable;
    private const string LaneHeader = "X-Workshop-Lane";
    public HttpClient Client { get; }
    public bool CandidateUnavailable { set => Volatile.Write(ref _candidateUnavailable, value); }
    public int Exposure
    {
        set
        {
            if (value is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(value));
            Volatile.Write(ref _exposure, value);
        }
    }

    private GatewayWorkshop(WebApplication legacy, WebApplication candidate, WebApplication gateway)
    {
        (_legacy, _candidate, _gateway) = (legacy, candidate, gateway);
        Client = Lab.Client(gateway);
    }

    public static async Task<GatewayWorkshop> Start(bool canary)
    {
        var legacy = Lab.HttpBuilder().Build();
        var candidate = Lab.HttpBuilder().Build();
        WebApplication? gateway = null;
        GatewayWorkshop? workshop = null;
        RouteProduct(legacy, "legacy", () => false);
        RouteProduct(candidate, "candidate", () => workshop is { } active && Volatile.Read(ref active._candidateUnavailable));
        try
        {
            await legacy.StartAsync();
            await candidate.StartAsync();
            var builder = Lab.HttpBuilder();
            var candidateRoute = new RouteConfig
            {
                RouteId = "product-candidate", ClusterId = "candidate", Order = 0,
                Match = canary ? new RouteMatch
                {
                    Path = "/catalog/items/{id}", Methods = ["GET"],
                    Headers = [new RouteHeader { Name = LaneHeader, Values = ["candidate"], Mode = HeaderMatchMode.ExactHeader }],
                } : new RouteMatch { Path = "/catalog/items/{id}", Methods = ["GET"] },
            };
            builder.Services.AddReverseProxy().LoadFromMemory(
                [candidateRoute,
                 new RouteConfig { RouteId = "list-legacy", ClusterId = "legacy", Order = 5, Match = new RouteMatch { Path = "/catalog/items", Methods = ["GET"] } },
                 new RouteConfig { RouteId = "product-legacy", ClusterId = "legacy", Order = 10, Match = new RouteMatch { Path = "/catalog/items/{id}", Methods = ["GET"] } }],
                [Cluster("legacy", legacy), Cluster("candidate", candidate)]);
            gateway = builder.Build();
            if (canary)
            {
                gateway.Use(async (HttpContext context, Func<Task> next) =>
                {
                    // This lab uses numbered demo shoppers. Real gateways derive cohort from trusted identity.
                    context.Request.Headers.Remove(LaneHeader);
                    if (int.TryParse(context.Request.Headers["X-Workshop-Shopper"], out var bucket) && bucket >= 0
                        && workshop is { } active && bucket < Volatile.Read(ref active._exposure))
                        context.Request.Headers[LaneHeader] = "candidate";
                    await next();
                });
            }
            gateway.UseRouting();
            gateway.MapReverseProxy();
            await gateway.StartAsync();
            workshop = new GatewayWorkshop(legacy, candidate, gateway);
            return workshop;
        }
        catch
        {
            if (gateway is not null) await gateway.DisposeAsync();
            await candidate.DisposeAsync();
            await legacy.DisposeAsync();
            throw;
        }
    }

    private static ClusterConfig Cluster(string id, WebApplication app) => new()
    {
        ClusterId = id,
        Destinations = new Dictionary<string, DestinationConfig> { [id] = new() { Address = app.Urls.Single() } },
    };

    private static void RouteProduct(WebApplication app, string backend, Func<bool> down)
    {
        var product = new Product("canyon-mug", "Canyon Mug", 14.90m);
        app.MapGet("/catalog/items", (HttpContext context) =>
        {
            context.Response.Headers["X-Workshop-Backend"] = backend;
            return Results.Ok(new[] { product });
        });
        app.MapGet("/catalog/items/{id}", (string id, HttpContext context) =>
        {
            context.Response.Headers["X-Workshop-Backend"] = backend;
            if (down()) return Results.StatusCode(503);
            return id == product.Id ? Results.Ok(product) : Results.NotFound();
        });
    }

    public static string Backend(HttpResponseMessage response) => response.Headers.GetValues("X-Workshop-Backend").Single();

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _gateway.DisposeAsync();
        await _candidate.DisposeAsync();
        await _legacy.DisposeAsync();
    }
}
