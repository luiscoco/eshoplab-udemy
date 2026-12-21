using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

var builder = DistributedApplication.CreateBuilder(args);

var storefront = builder.AddDotnetProject("storefront", "../Shop.Storefront/Shop.Storefront.csproj")
    .WithExternalHttpEndpoints().WithHttpHealthCheck("/health");

var postgres = builder.AddPostgres("postgres").WithImageTag("18-alpine");
if (!string.Equals(builder.Configuration["ShopLab:EphemeralData"], "true", StringComparison.OrdinalIgnoreCase))
    postgres.WithDataVolume();
var catalogDb = postgres.AddDatabase("catalogdb");
var ordersDb = postgres.AddDatabase("ordersdb");
var webhooksDb = postgres.AddDatabase("webhooksdb");
var redis = builder.AddRedis("basket-cache").WithImageTag("8.10");
var broker = builder.AddRabbitMQ("event-broker").WithImageTag("4.4")
    .WithEnvironment("RABBITMQ_SERVER_ADDITIONAL_ERL_ARGS", "+S 2:2 +SDio 2 +SDcpu 2");

var catalog = builder.AddDotnetProject("catalog", "../Shop.Catalog/Shop.Catalog.csproj")
    .WithReference(catalogDb).WaitFor(catalogDb).WithHttpHealthCheck("/db-ready")
    .WithReference(broker).WaitFor(broker);
catalog.WithEnvironment("CatalogSeed__Enabled",
    builder.Configuration["CatalogSeed:Enabled"] ?? "false");

var supportAnalysis = string.Equals(builder.Configuration["SupportAnalysis:Enabled"], "true", StringComparison.OrdinalIgnoreCase);
IResourceBuilder<DotnetProjectResource>? hostedAgent = null;
if (string.Equals(builder.Configuration["Agent:Enabled"], "true", StringComparison.OrdinalIgnoreCase))
{
    var provider = builder.Configuration["Agent:Provider"] ?? "Fixture";
    var agent = builder.AddDotnetProject("shopping-agent", "../Shop.Agent/Shop.Agent.csproj", options => options.ExcludeLaunchProfile = true)
        .WithHttpEndpoint(port: 5194, name: "http")
        .WithHttpHealthCheck("/health")
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
        .WithEnvironment("Agent__Provider", provider)
        .WithEnvironment("CatalogUrl", catalog.GetEndpoint("http"))
        .WaitFor(catalog);
    if (string.Equals(provider, "OpenAI", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(provider, "OpenAiSdk", StringComparison.OrdinalIgnoreCase))
    {
        var python = builder.Configuration["Agent:Python"] ?? "python";
        var sdk = builder.AddExecutable("shopping-agent-sdk", python, "../Shop.Agent.Sdk", "worker.py")
            .WithHttpEndpoint(port: 5195, name: "http", env: "PORT", isProxied: false)
            .WithHttpHealthCheck("/health")
            .WithEnvironment("CATALOG_URL", catalog.GetEndpoint("http"))
            .WithEnvironment("OPENAI_MODEL", builder.Configuration["Agent:Model"] ?? "gpt-5.4-mini")
            .WithEnvironment("SHOP_AGENT_MAX_TURNS", builder.Configuration["Agent:MaxModelTurns"] ?? "8")
            .WithEnvironment("SHOP_AGENT_MAX_CATALOG_CALLS", builder.Configuration["Agent:MaxCatalogCalls"] ?? "9")
            .WithEnvironment("OPENAI_API_KEY", builder.AddParameter("openaiApiKey", secret: true))
            .WaitFor(catalog);
        agent.WithEnvironment("Agent__SdkUrl", sdk.GetEndpoint("http")).WaitFor(sdk);
        hostedAgent = agent;
    }
    storefront.WithEnvironment("ShoppingAgentUrl", agent.GetEndpoint("http"))
        .WithEnvironment("ShoppingRollout__Percent", builder.Configuration["ShoppingRollout:Percent"] ?? "100")
        .WaitFor(agent);
    if (builder.Configuration["ShoppingRollout:ControlFile"] is { } rolloutControl)
        storefront.WithEnvironment("ShoppingRollout__ControlFile", rolloutControl);
}

var storefrontSecret = builder.AddParameter("storefrontSecret", secret: true);
var shopperPassword = builder.AddParameter("shopperPassword", secret: true);
var operatorPassword = builder.AddParameter("operatorPassword",
    new Aspire.Hosting.ApplicationModel.GenerateParameterDefault { MinLength = 30 }, secret: true, persist: false);
const string authority = "http://localhost:5184/realms/shop";
#pragma warning disable ASPIRECERTIFICATES001
var identity = builder.AddKeycloak("identity", 5184).WithImageTag("26.8.2").WithRealmImport("./Realms")
    .WithoutHttpsCertificate()
    .WithEndpoint("http", endpoint => { endpoint.IsProxied = false; endpoint.TargetPort = 8080; })
    .WithEnvironment("KC_HOSTNAME", "http://localhost:5184")
    .WithEnvironment("ESHOP_STOREFRONT_ORIGIN", "http://localhost:5180")
    .WithEnvironment("KC_HEALTH_ENABLED", "true")
    .WithEnvironment("ESHOP_STOREFRONT_SECRET", storefrontSecret)
    .WithEnvironment("ESHOP_OPERATOR_PASSWORD", operatorPassword)
    .WithEnvironment("ESHOP_SHOPPER_PASSWORD", shopperPassword);
#pragma warning restore ASPIRECERTIFICATES001
storefront.WithEnvironment("Identity__Authority", authority)
    .WithEnvironment("Identity__ClientSecret", storefrontSecret).WaitForStart(identity);
catalog.WithEnvironment("Identity__Authority", authority);

var basket = builder.AddDotnetProject("basket", "../Shop.Basket/Shop.Basket.csproj")
    .WithEndpoint("http", endpoint => endpoint.IsProxied = false)
    .WithReference(redis).WaitFor(redis).WaitForStart(identity)
    .WithReference(broker).WaitFor(broker)
    .WithEnvironment("Identity__Authority", authority);

var orders = builder.AddDotnetProject("orders", "../Shop.Orders/Shop.Orders.csproj")
    .WithReference(ordersDb).WaitFor(ordersDb).WaitFor(catalog).WaitFor(basket)
    .WithEnvironment("Identity__Authority", authority)
    .WithEnvironment("CatalogUrl", catalog.GetEndpoint("http"))
    .WithEnvironment("BasketUrl", basket.GetEndpoint("http"));
orders.WithReference(broker).WaitFor(broker);
orders.WithEnvironment("OrderWorkflow__GraceSeconds", builder.Configuration["OrderWorkflow:GraceSeconds"] ?? "0");
orders.WithEnvironment("SupportAnalysis__Enabled", supportAnalysis ? "true" : "false");
if (supportAnalysis)
{
    if (hostedAgent is null) throw new InvalidOperationException("Enable the hosted Agents SDK before support analysis.");
    builder.AddDotnetProject("orders-support-worker", "../Shop.Orders/Shop.Orders.csproj",
            options => options.ExcludeLaunchProfile = true)
        .WithHttpEndpoint(name: "http").WithHttpHealthCheck("/health")
        .WithEnvironment("SupportAnalysis__WorkerOnly", "true")
        .WithEnvironment("SupportAnalysis__AgentUrl", hostedAgent.GetEndpoint("http"))
        .WithReference(ordersDb).WithReference(broker).WaitFor(orders).WaitFor(hostedAgent);
}

builder.AddDotnetProject("payment-processor", "../Shop.Payment/Shop.Payment.csproj")
    .WithReference(broker).WaitFor(broker);

storefront.WithEnvironment("CatalogUrl", catalog.GetEndpoint("http")).WaitFor(catalog);
storefront.WithEnvironment("BasketUrl", basket.GetEndpoint("http")).WaitFor(basket);
storefront.WithEnvironment("OrdersUrl", orders.GetEndpoint("http")).WaitFor(orders);

var callbackKey = builder.AddParameter("callbackKey", secret: true);
var receiver = builder.AddDotnetProject("webhook-receiver", "../Shop.WebhookReceiver/Shop.WebhookReceiver.csproj")
    .WithEnvironment("Webhook__Secret", callbackKey);
var secondReceiver = builder.AddDotnetProject("webhook-secondary", "../Shop.WebhookReceiver/Shop.WebhookReceiver.csproj",
        options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(port: 5188, name: "http")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Webhook__Secret", callbackKey)
    .WithEnvironment("Webhook__Database", Path.Combine(Path.GetTempPath(), "eshoplab-webhook-secondary.db"))
    .WithEnvironment("Webhook__DemoFailure", builder.Configuration["ReferenceDemo:FailSecondary"] ?? "false");
var webhooks = builder.AddDotnetProject("webhooks", "../Shop.Webhooks/Shop.Webhooks.csproj")
    .WithReference(webhooksDb).WaitFor(webhooksDb).WithReference(broker).WaitFor(broker)
    .WaitForStart(identity).WaitForStart(receiver).WaitForStart(secondReceiver).WithHttpHealthCheck("/health")
    .WithEnvironment("Identity__Authority", authority)
    .WithEnvironment("Webhook__Secret", callbackKey)
    .WithEnvironment("Webhook__Receiver", receiver.GetEndpoint("http"))
    .WithEnvironment("Webhook__Secondary", secondReceiver.GetEndpoint("http"));
storefront.WithEnvironment("WebhooksUrl", webhooks.GetEndpoint("http")).WaitFor(webhooks);

builder.AddDotnetProject("mobile-gateway", "../Shop.MobileGateway/Shop.MobileGateway.csproj")
    .WithEnvironment("CatalogUrl", catalog.GetEndpoint("http"))
    .WithEnvironment("Identity__Authority", authority)
    .WithEnvironment("BasketUrl", basket.GetEndpoint("http"))
    .WithEnvironment("OrdersUrl", orders.GetEndpoint("http"))
    .WithExternalHttpEndpoints().WaitFor(catalog).WaitFor(basket).WaitFor(orders);

catalog.WithEnvironment("Search__Enabled", builder.Configuration["Search:Enabled"] ?? "false");

builder.Build().Run();
