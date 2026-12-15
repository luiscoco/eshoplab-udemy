using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using StackExchange.Redis;

using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(75));
var ct = limit.Token;
var postgres = Required("ESHOP_RECOVERY_POSTGRES");
await using var orders = NpgsqlDataSource.Create(postgres);
await Execute(orders, "CREATE SCHEMA inventory");
var catalogConnection = new NpgsqlConnectionStringBuilder(postgres) { SearchPath = "inventory" }.ConnectionString;
await using var catalog = NpgsqlDataSource.Create(catalogConnection);
await Execute(catalog, "CREATE TABLE products (id uuid PRIMARY KEY, available_quantity integer NOT NULL)");
var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["ConnectionStrings:catalogdb"] = catalogConnection,
    ["ConnectionStrings:event-broker"] = Required("ESHOP_RECOVERY_RABBIT")
}).Build();
using var redis = await ConnectionMultiplexer.ConnectAsync(Required("ESHOP_RECOVERY_REDIS"));
var cache = redis.GetDatabase();
var storage = new CheckoutStorage(orders);
await storage.Initialize(ct);

var owner = Guid.NewGuid().ToString();
var product = Guid.NewGuid();
var key = Guid.NewGuid();
var basket = (RedisKey)$"basket:{owner}";
const string version = "checkout-version";
await Execute(catalog, "INSERT INTO products VALUES($1, 5)", product);
await cache.HashSetAsync(basket, "version", version);
var items = new List<OrderLine> { new(product, "Recovery fixture", 2, 1500, "EUR") };
var address = new ShippingAddress("Demo Shopper", "1 Demo Lane", "Madrid", "28001", "ES");
var receipt = await storage.Insert(owner, key, "same-request", version, address, items, decline: false, ct);
var repeated = await storage.Insert(owner, key, "same-request", version, address, items, decline: false, ct);
Check(repeated.Id == receipt.Id, "The same checkout key returned a different order.");
Check((long)(await Read(orders, "SELECT count(*) FROM shop_outbox"))! == 1, "The repeated checkout created another event.");
Console.WriteLine("Repeated checkout kept one order and one outbox event.");

// Persist the exact inventory effect that survives a stop before the order update.
await using (var beforeRestart = new CatalogInventory(config))
{
    await beforeRestart.Initialize(ct);
    Check(await beforeRestart.Reserve(receipt.Id, items.ToArray(), ct), "Could not hold fixture inventory.");
}
Check(await Quantity() == 3, "The initial reservation did not take exactly two items.");
Check((await storage.Find(owner, receipt.Id, ct))?.Status == "Submitted", "Expected an unfinished order after the reservation.");
Console.WriteLine("Persisted a stock hold and disposed the inventory component before updating the order.");

await RunWorkers();
Check((await storage.Find(owner, receipt.Id, ct))?.Status == "Paid", "Restarted fulfillment did not finish payment.");
Check(await Quantity() == 3, "Restarted fulfillment took stock twice.");
Check(!await cache.KeyExistsAsync(basket), "The purchased basket version was not removed.");
Console.WriteLine("A fresh worker completed the order without taking stock twice.");

// Replay the same recorded event and model a shopper who has already changed the basket.
await cache.HashSetAsync(basket, "version", "new-version");
await Execute(orders, "UPDATE shop_outbox SET sent_at=NULL WHERE order_id=$1", receipt.Id);
await RunWorkers();
Check(await Quantity() == 3, "Replayed delivery took stock again.");
Check((await cache.HashGetAsync(basket, "version")).ToString() == "new-version", "Replay removed a changed basket.");
Console.WriteLine("Replayed delivery preserved inventory and the shopper's newer basket.");

async Task<int> Quantity() => (int)(await Read(catalog, "SELECT available_quantity FROM products WHERE id=$1", product))!;

async Task RunWorkers()
{
    await using var inventory = new CatalogInventory(config);
    var logger = new CompletionLog();
    using var relay = new OutboxRelay(orders, config, NullLogger<OutboxRelay>.Instance);
    using var worker = new Fulfillment(orders, inventory, redis, config, logger);
    await relay.StartAsync(ct);
    try
    {
        await worker.StartAsync(ct);
        await logger.Completed.Task.WaitAsync(ct);
    }
    finally
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await Task.WhenAll(worker.StopAsync(stop.Token), relay.StopAsync(stop.Token));
    }
}

async Task Execute(NpgsqlDataSource database, string sql, params object[] values)
{
    await using var connection = await database.OpenConnectionAsync(ct);
    await using var command = CheckoutStorage.Command(connection, null, sql, values);
    await command.ExecuteNonQueryAsync(ct);
}

async Task<object?> Read(NpgsqlDataSource database, string sql, params object[] values)
{
    await using var connection = await database.OpenConnectionAsync(ct);
    await using var command = CheckoutStorage.Command(connection, null, sql, values);
    return await command.ExecuteScalarAsync(ct);
}

static void Check(bool success, string message)
{
    if (!success) throw new InvalidOperationException(message);
}

static string Required(string name) => Environment.GetEnvironmentVariable(name)
    ?? throw new InvalidOperationException($"Run npm run test:recovery to supply {name}.");

sealed class CompletionLog : ILogger<Fulfillment>
{
    public TaskCompletionSource Completed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Information;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (logLevel == LogLevel.Information && formatter(state, exception).EndsWith(" is Paid.", StringComparison.Ordinal))
            Completed.TrySetResult();
    }
}
