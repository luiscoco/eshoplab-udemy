using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var storefront = builder.AddDotnetProject("storefront", "../Shop.Storefront/Shop.Storefront.csproj")
    .WithExternalHttpEndpoints().WithHttpHealthCheck("/health");

builder.Build().Run();
