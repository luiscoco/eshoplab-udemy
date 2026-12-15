using Microsoft.EntityFrameworkCore;
using Shop.Catalog.Data;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("catalogdb")));
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    await db.Database.MigrateAsync();
}
app.MapGet("/db-ready", async (CatalogDbContext db) =>
{
    var pending = await db.Database.GetPendingMigrationsAsync();
    return pending.Any() ? Results.StatusCode(503)
        : Results.Ok(new { database = db.Database.GetDbConnection().Database });
});
app.MapDefaultEndpoints();
app.Run();
return 0;
