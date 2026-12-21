using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Microsoft.Extensions.Hosting;
using Shop.Basket;
using Shop.Catalog.Inventory;
using Shop.Messaging;
using Shop.Payment;
using StackExchange.Redis;

using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(75));
using var diagnostics = LoggerFactory.Create(builder => builder.AddSimpleConsole());
var ct = limit.Token;
var postgres = Required("ESHOP_RECOVERY_POSTGRES");
await using var orders = NpgsqlDataSource.Create(postgres);
await Execute(orders, "CREATE SCHEMA inventory");
var catalogConnection = new NpgsqlConnectionStringBuilder(postgres) { SearchPath = "inventory" }.ConnectionString;
await using var catalog = NpgsqlDataSource.Create(catalogConnection);
await Execute(catalog, "CREATE TABLE products (id uuid PRIMARY KEY, available_quantity integer NOT NULL, is_active boolean NOT NULL DEFAULT true)");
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
await Execute(catalog, "INSERT INTO products(id,available_quantity) VALUES($1, 5)", product);
await cache.HashSetAsync(basket, "version", version);
var items = new List<OrderLine> { new(product, "Recovery fixture", 2, 1500, "EUR") };
var address = new ShippingAddress("Demo Shopper", "1 Demo Lane", "Madrid", "28001", "ES");
var stockLines = new[] { new StockLine(product, 2) };
var receipt = await storage.Insert(owner, key, "same-request", version, address, items, decline: false, ct);
var repeated = await storage.Insert(owner, key, "same-request", version, address, items, decline: false, ct);
Check(repeated.Id == receipt.Id, "The same checkout key returned a different order.");
Check((long)(await Read(orders, "SELECT count(*) FROM shop_outbox"))! == 1, "The repeated checkout created another event.");
Console.WriteLine("Repeated checkout kept one order and one outbox event.");

// Catalog can persist a reservation before an ordering worker sees the result.
var reservations = new CatalogReservations(catalog);
await reservations.Initialize(ct);
Check(await reservations.Reserve(receipt.Id, stockLines, ct), "Could not hold fixture inventory.");
Check(await Quantity() == 3, "The initial reservation did not take exactly two items.");
Check((await storage.Find(owner, receipt.Id, ct))?.Status == "Submitted", "Expected an unfinished order after the reservation.");
Console.WriteLine("Persisted a Catalog stock hold before the ordering worker saw its result.");

await RunWorkers(paid: true, replay: false);
Check((await storage.Find(owner, receipt.Id, ct))?.Status == "Paid", "Restarted fulfillment did not finish payment.");
Check(await Quantity() == 3, "Restarted fulfillment took stock twice.");
var cleared = await cache.HashGetAsync(basket, ["version", "lines"]);
Check(cleared[0].HasValue && cleared[0].ToString() != version && cleared[1].ToString() == "[]",
    "The paid basket was not cleared with a new version.");
Console.WriteLine("A fresh worker completed the order without taking stock twice.");

// Replay the same recorded event and model a shopper who has already changed the basket.
await cache.HashSetAsync(basket, "version", "new-version");
await Execute(orders, "UPDATE shop_outbox SET sent_at=NULL WHERE order_id=$1 AND topic IN ($2,$3)",
    receipt.Id, Broker.CheckoutTopic, Broker.PaidTopic);
await RunWorkers(paid: true, replay: true);
Check(await Quantity() == 3, "Replayed delivery took stock again.");
Check((await cache.HashGetAsync(basket, "version")).ToString() == "new-version", "Replay removed a changed basket.");
Console.WriteLine("Replayed delivery preserved inventory and the shopper's newer basket.");

var rejected = await storage.Insert(owner, Guid.NewGuid(), "declined-request", "new-version", address, items,
    decline: true, ct);
await RunWorkers(paid: false, replay: false);
Check((await storage.Find(owner, rejected.Id, ct))?.Status == "Cancelled", "The declined order was not cancelled.");
Check(await Quantity() == 3, "The declined payment did not release its stock.");
Check((await cache.HashGetAsync(basket, "version")).ToString() == "new-version", "Declining a payment cleared the basket.");
Console.WriteLine("An independent payment decline cancelled the order and Catalog released its inventory.");

var delayed = await storage.Insert(owner, Guid.NewGuid(), "delayed-request", "new-version", address, items,
    decline: false, ct, graceSeconds: 2);
Check(!await new OrderValidation(orders).Claim(delayed.Id, ct), "An order started validation before its deadline.");
await Task.Delay(TimeSpan.FromSeconds(2.2), ct);
await RunWorkers(paid: true, replay: false);
Check((await storage.Find(owner, delayed.Id, ct))?.Status == "Paid", "A new worker did not resume the overdue order.");
Check(await Quantity() == 1, "The recovered order did not make exactly one reservation.");
Console.WriteLine("A restarted worker resumed an order after its persisted validation deadline.");

async Task<int> Quantity() => (int)(await Read(catalog, "SELECT available_quantity FROM products WHERE id=$1", product))!;

async Task RunWorkers(bool paid, bool replay)
{
    var orderLog = new CompletionLog<OrderWorkflow>(Broker.CheckoutTopic);
    var catalogLog = new CompletionLog<CatalogStockWorker>(Broker.StockCompletionTopic);
    var basketLog = new CompletionLog<BasketPaidWorker>(Broker.PaidTopic);
    using var relay = new OutboxRelay(orders, config, diagnostics.CreateLogger<OutboxRelay>());
    var validation = new OrderValidation(orders);
    using var workflow = new OrderWorkflow(orders, validation, config, orderLog);
    using var scheduler = new OrderValidationScheduler(validation, NullLogger<OrderValidationScheduler>.Instance);
    using var inventory = new CatalogStockWorker(reservations, config, catalogLog);
    using var payment = new PaymentWorker(config, NullLogger<PaymentWorker>.Instance);
    using var basketWorker = new BasketPaidWorker(redis, config, basketLog);
    BackgroundService[] workers = [relay, workflow, scheduler, inventory, payment, basketWorker];
    try
    {
        foreach (var worker in workers) await worker.StartAsync(ct);
        await orderLog.Completed.Task.WaitAsync(ct);
        if (!replay) await catalogLog.Completed.Task.WaitAsync(ct);
        if (paid) await basketLog.Completed.Task.WaitAsync(ct);
    }
    finally
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await Task.WhenAll(workers.Select(worker => worker.StopAsync(stop.Token)));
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

sealed class CompletionLog<T>(string topic) : ILogger<T>
{
    public TaskCompletionSource Completed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (logLevel >= LogLevel.Warning) Console.Error.WriteLine(formatter(state, exception));
        if (logLevel == LogLevel.Information && formatter(state, exception).StartsWith($"Handled {topic} for order ", StringComparison.Ordinal))
            Completed.TrySetResult();
    }
}
