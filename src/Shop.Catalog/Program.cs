using Microsoft.EntityFrameworkCore;
using Shop.Catalog.Data;
using Shop.Catalog.Seed;
using Shop.Catalog.Inventory;
using Npgsql;
using Shop.Messaging;
using Microsoft.AspNetCore.Authentication.JwtBearer;

if (args.Contains("--validate-fixtures", StringComparer.Ordinal))
{
    try
    {
        var products = await CatalogFixtureReader.ReadAsync(CancellationToken.None);
        Console.WriteLine($"Validated {products.Count} products and their image checksums.");
        return 0;
    }
    catch (InvalidDataException error)
    {
        Console.Error.WriteLine(error.Message);
        return 2;
    }
}

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddOpenApi("v1");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Authority = builder.Configuration["Identity:Authority"];
    options.Audience = "shop-api";
    options.MapInboundClaims = false;
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
});
builder.Services.AddAuthorizationBuilder().AddPolicy("catalog-operator",
    policy => policy.RequireAuthenticatedUser().RequireClaim("shop_role", "operator"));
builder.Services.AddOpenTelemetry().WithTracing(tracing => tracing.AddSource(MessageWorker.Instrumentation));
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("catalogdb")!));
builder.Services.AddSingleton<CatalogReservations>();
var managesInventory = !string.IsNullOrEmpty(builder.Configuration.GetConnectionString("event-broker"));
if (managesInventory) builder.Services.AddHostedService<CatalogStockWorker>();
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("catalogdb")));
var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapOpenApi();
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Catalog:ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    await db.Database.MigrateAsync();

    if (app.Configuration.GetValue<bool>("CatalogSeed:Enabled"))
        await CatalogSeeder.Apply(db, app.Lifetime.ApplicationStopping);

}
if (managesInventory)
    await app.Services.GetRequiredService<CatalogReservations>().Initialize(app.Lifetime.ApplicationStopping);
app.MapGet("/db-ready", async (CatalogDbContext db) =>
{
    var pending = await db.Database.GetPendingMigrationsAsync();
    return pending.Any() ? Results.StatusCode(503)
        : Results.Ok(new { database = db.Database.GetDbConnection().Database });
});
app.MapCatalog();
app.MapCatalogManagement();
app.MapFixtureSearch();
app.MapDefaultEndpoints();
app.Run();
return 0;
