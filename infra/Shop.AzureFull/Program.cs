using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

var builder = DistributedApplication.CreateBuilder(args);
builder.AddAzureContainerAppEnvironment("shop-environment");

var catalogDb = builder.AddParameter("catalogConnection", secret: true);
var ordersDb = builder.AddParameter("ordersConnection", secret: true);
var webhooksDb = builder.AddParameter("webhooksConnection", secret: true);
var redis = builder.AddParameter("redisConnection", secret: true);
var broker = builder.AddParameter("rabbitConnection", secret: true);
var identityDb = builder.AddParameter("identityJdbc", secret: true);
var identityDbUser = builder.AddParameter("identityDbUser", secret: true);
var identityDbPassword = builder.AddParameter("identityDbPassword", secret: true);
var identityOrigin = builder.AddParameter("identityOrigin");
var storefrontOrigin = builder.AddParameter("storefrontOrigin");
var storefrontSecret = builder.AddParameter("storefrontSecret", secret: true);
var demoShopperPassword = builder.AddParameter("shopperPassword", secret: true);
var demoOperatorPassword = builder.AddParameter("operatorPassword", secret: true);
var callbackKey = builder.AddParameter("callbackKey", secret: true);

var authority = ReferenceExpression.Create($"{identityOrigin}/realms/shop");
builder.AddDockerfile("identity", "../../src/Shop.AppHost", "Identity.Dockerfile")
    .WithHttpEndpoint(targetPort: 8080, name: "http").WithExternalHttpEndpoints()
    .WithEnvironment("KC_DB", "postgres")
    .WithEnvironment("KC_DB_URL", identityDb)
    .WithEnvironment("KC_DB_USERNAME", identityDbUser)
    .WithEnvironment("KC_DB_PASSWORD", identityDbPassword)
    .WithEnvironment("KC_HTTP_ENABLED", "true")
    .WithEnvironment("KC_PROXY_HEADERS", "xforwarded")
    .WithEnvironment("KC_HOSTNAME", identityOrigin)
    .WithEnvironment("ESHOP_STOREFRONT_ORIGIN", storefrontOrigin)
    .WithEnvironment("ESHOP_STOREFRONT_SECRET", storefrontSecret)
    .WithEnvironment("ESHOP_SHOPPER_PASSWORD", demoShopperPassword)
    .WithEnvironment("ESHOP_OPERATOR_PASSWORD", demoOperatorPassword);

var catalog = builder.AddDotnetProject("catalog", "../../src/Shop.Catalog/Shop.Catalog.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithEnvironment("ConnectionStrings__catalogdb", catalogDb)
    .WithEnvironment("ConnectionStrings__event-broker", broker)
    .WithEnvironment("Catalog__ApplyMigrations", "true")
    .WithEnvironment("CatalogSeed__Enabled", "true")
    .WithEnvironment("Identity__Authority", authority);

var basket = builder.AddDotnetProject("basket", "../../src/Shop.Basket/Shop.Basket.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithEndpoint("http", endpoint => endpoint.Transport = "http2")
    .WithEnvironment("ConnectionStrings__basket-cache", redis)
    .WithEnvironment("ConnectionStrings__event-broker", broker)
    .WithEnvironment("Identity__Authority", authority);

var orders = builder.AddDotnetProject("orders", "../../src/Shop.Orders/Shop.Orders.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithEnvironment("ConnectionStrings__ordersdb", ordersDb)
    .WithEnvironment("ConnectionStrings__event-broker", broker)
    .WithEnvironment("CatalogUrl", catalog.GetEndpoint("http"))
    .WithEnvironment("BasketUrl", basket.GetEndpoint("http"))
    .WithEnvironment("Identity__Authority", authority)
    .WithEnvironment("OrderWorkflow__GraceSeconds", "12");

builder.AddDotnetProject("payment-processor", "../../src/Shop.Payment/Shop.Payment.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithEnvironment("ConnectionStrings__event-broker", broker);

var receiver = builder.AddDotnetProject("webhook-receiver", "../../src/Shop.WebhookReceiver/Shop.WebhookReceiver.csproj",
        options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithEnvironment("Webhook__Secret", callbackKey)
    .WithEnvironment("Webhook__EnableDemoReceiver", "true");
var secondary = builder.AddDotnetProject("webhook-secondary", "../../src/Shop.WebhookReceiver/Shop.WebhookReceiver.csproj",
        options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithEnvironment("Webhook__Secret", callbackKey)
    .WithEnvironment("Webhook__EnableDemoReceiver", "true");

var webhooks = builder.AddDotnetProject("webhooks", "../../src/Shop.Webhooks/Shop.Webhooks.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithEnvironment("ConnectionStrings__webhooksdb", webhooksDb)
    .WithEnvironment("ConnectionStrings__event-broker", broker)
    .WithEnvironment("Webhook__Secret", callbackKey)
    .WithEnvironment("Webhook__Receiver", receiver.GetEndpoint("http"))
    .WithEnvironment("Webhook__Secondary", secondary.GetEndpoint("http"))
    .WithEnvironment("Identity__Authority", authority);

builder.AddDotnetProject("storefront", "../../src/Shop.Storefront/Shop.Storefront.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(targetPort: 8080, name: "http").WithExternalHttpEndpoints()
    .WithEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true")
    .WithEnvironment("Identity__Authority", authority)
    .WithEnvironment("Identity__ClientSecret", storefrontSecret)
    .WithEnvironment("CatalogUrl", catalog.GetEndpoint("http"))
    .WithEnvironment("BasketUrl", basket.GetEndpoint("http"))
    .WithEnvironment("OrdersUrl", orders.GetEndpoint("http"))
    .WithEnvironment("WebhooksUrl", webhooks.GetEndpoint("http"));

builder.AddDotnetProject("mobile-gateway", "../../src/Shop.MobileGateway/Shop.MobileGateway.csproj", options => options.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(targetPort: 8080, name: "http").WithExternalHttpEndpoints()
    .WithEnvironment("Identity__Authority", authority)
    .WithEnvironment("CatalogUrl", catalog.GetEndpoint("http"))
    .WithEnvironment("BasketUrl", basket.GetEndpoint("http"))
    .WithEnvironment("OrdersUrl", orders.GetEndpoint("http"));

builder.Build().Run();
