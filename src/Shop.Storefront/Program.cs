using OpenTelemetry.Metrics;
using Grpc.Net.Client;
using Shop.Storefront;
using Shop.Storefront.Components;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddShopIdentity();
builder.Services.AddHttpClient("orders", client => client.BaseAddress = new Uri(builder.Configuration["OrdersUrl"]!));
builder.Services.AddHttpClient("webhooks", client => client.BaseAddress = new Uri(builder.Configuration["WebhooksUrl"]!));
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(builder.Configuration["BasketUrl"]!));
builder.Services.AddSingleton(sp => new Shop.Basket.Contracts.Basket.BasketClient(sp.GetRequiredService<GrpcChannel>()));
builder.Services.AddHttpClient<ShopCatalogClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["CatalogUrl"]!));
builder.Services.AddHttpClient("catalog-operator", client =>
    client.BaseAddress = new Uri(builder.Configuration["CatalogUrl"]!));
builder.Services.AddSingleton<ShoppingRollout>();
builder.Services.AddSingleton<ShoppingRolloutSignals>();
builder.Services.AddOpenTelemetry().WithMetrics(metrics => metrics.AddMeter(ShoppingRolloutSignals.MeterName));
builder.Services.AddSingleton<ShoppingAgentClient>();
builder.Services.AddSingleton<AssistantBasketTickets>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAccount();
app.MapBasket();
app.MapAssistantBasket();
app.MapCheckout();
app.MapOrderSupport();
app.MapSupportCases();
app.MapSupportInbox();
app.MapProductComparison();
app.MapCatalogOperator();
app.MapOrderOperator();
app.MapWebhookManagement();
app.MapGet("/product-images/{id:guid}", (Guid id, ShopCatalogClient catalog, CancellationToken ct) => catalog.Image(id, ct));
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();
app.Run();
