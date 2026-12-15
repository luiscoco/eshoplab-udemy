using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var storefront = builder.AddDotnetProject("storefront", "../Shop.Storefront/Shop.Storefront.csproj")
    .WithExternalHttpEndpoints().WithHttpHealthCheck("/health");

var postgres = builder.AddPostgres("postgres").WithImageTag("18-alpine").WithDataVolume();
var catalogDb = postgres.AddDatabase("catalogdb");
var ordersDb = postgres.AddDatabase("ordersdb");
postgres.AddDatabase("paymentsdb");
postgres.AddDatabase("webhooksdb");
var redis = builder.AddRedis("basket-cache").WithImageTag("8.10");
var broker = builder.AddRabbitMQ("event-broker").WithImageTag("4.4")
    .WithEnvironment("RABBITMQ_SERVER_ADDITIONAL_ERL_ARGS", "+S 2:2 +SDio 2 +SDcpu 2");

var catalog = builder.AddDotnetProject("catalog", "../Shop.Catalog/Shop.Catalog.csproj")
    .WithReference(catalogDb).WaitFor(catalogDb).WithHttpHealthCheck("/db-ready");
catalog.WithEnvironment("CatalogSeed__Enabled",
    builder.Configuration["CatalogSeed:Enabled"] ?? "false");

builder.Build().Run();
