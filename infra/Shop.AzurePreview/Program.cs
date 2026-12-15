using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);
builder.AddAzureContainerAppEnvironment("demo-env");
var catalogConnection = builder.AddParameter("catalogConnection", secret: true);
var catalog = builder.AddDotnetProject("catalog", "../../src/Shop.Catalog/Shop.Catalog.csproj")
    .WithEnvironment("ConnectionStrings__catalogdb", catalogConnection);
builder.AddDotnetProject("mobile-gateway", "../../src/Shop.MobileGateway/Shop.MobileGateway.csproj")
    .WithEnvironment("CatalogUrl", catalog.GetEndpoint("http"))
    .WithExternalHttpEndpoints();
builder.Build().Run();
