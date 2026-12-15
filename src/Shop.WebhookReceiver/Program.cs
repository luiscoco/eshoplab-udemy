using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsDevelopment() && !builder.Configuration.GetValue<bool>("Webhook:EnableDemoReceiver"))
    throw new InvalidOperationException("The demo webhook receiver must be enabled explicitly.");
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 16_384);
var secret = Encoding.UTF8.GetBytes(builder.Configuration["Webhook:Secret"]
    ?? throw new InvalidOperationException("Set the local webhook signing key."));
var database = new SqliteConnectionStringBuilder
{
    DataSource = builder.Configuration["Webhook:Database"]
        ?? Path.Combine(Path.GetTempPath(), "eshoplab-webhook-receipts.db"),
    Pooling = false,
}.ConnectionString;

await using (var db = new SqliteConnection(database))
{
    await db.OpenAsync();
    await using var schema = db.CreateCommand();
    schema.CommandText = """
        CREATE TABLE IF NOT EXISTS receipts (
            owner TEXT NOT NULL, id TEXT NOT NULL, order_id TEXT NOT NULL,
            PRIMARY KEY(owner, id)
        )
        """;
    await schema.ExecuteNonQueryAsync();
}

var app = builder.Build();
var serializer = new JsonSerializerOptions(JsonSerializerDefaults.Web);
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/", async (CancellationToken ct) =>
{
    await using var db = new SqliteConnection(database);
    await db.OpenAsync(ct);
    await using var command = db.CreateCommand();
    command.CommandText = "SELECT COUNT(*) FROM receipts";
    var receipts = await command.ExecuteScalarAsync(ct);
    return Results.Content($"""
        <!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
        <title>Webhook receiver · eShopLab</title><body style="font:18px system-ui;max-width:680px;margin:6rem auto;padding:1rem;color:#153b34">
        <h1>eShopLab webhook receiver</h1><p>Verified callbacks: {receipts}</p><p>Only fresh, signed callbacks for the addressed shopper are recorded.</p></body></html>
        """, "text/html; charset=utf-8");
});
app.MapPost("/callbacks/{owner:guid}", async (Guid owner, HttpContext http, CancellationToken ct) =>
{
    var stamp = http.Request.Headers["Webhook-Timestamp"].ToString();
    if (!long.TryParse(stamp, out var seconds) ||
        seconds < DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 300 ||
        seconds > DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 30)
        return Results.Unauthorized();
    var signature = http.Request.Headers["Webhook-Signature"].ToString();
    if (signature.Length != 64 || !signature.All(char.IsAsciiHexDigit))
        return Results.Unauthorized();

    await using var buffer = new MemoryStream();
    await http.Request.Body.CopyToAsync(buffer, ct);
    var body = buffer.ToArray();
    using var mac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, secret);
    mac.AppendData(Encoding.ASCII.GetBytes(stamp + "."));
    mac.AppendData(body);
    if (!CryptographicOperations.FixedTimeEquals(mac.GetHashAndReset(), Convert.FromHexString(signature)))
        return Results.Unauthorized();

    PaidEvent? paid;
    try { paid = JsonSerializer.Deserialize<PaidEvent>(body, serializer); }
    catch (JsonException) { return Results.BadRequest(); }
    if (paid is null || paid.Id == Guid.Empty || paid.OrderId == Guid.Empty ||
        paid.Type is not ("order.paid" or "order.shipped"))
        return Results.BadRequest();
    if (paid.Owner != owner) return Results.StatusCode(403);
    if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Webhook:DemoFailure"))
        return Results.StatusCode(503);

    await using var db = new SqliteConnection(database);
    await db.OpenAsync(ct);
    await using var receipt = db.CreateCommand();
    receipt.CommandText = """
        INSERT INTO receipts(owner, id, order_id) VALUES ($owner, $id, $order)
        ON CONFLICT(owner, id) DO NOTHING
        """;
    receipt.Parameters.AddWithValue("$owner", owner.ToString());
    receipt.Parameters.AddWithValue("$id", paid.Id.ToString());
    receipt.Parameters.AddWithValue("$order", paid.OrderId.ToString());
    var inserted = await receipt.ExecuteNonQueryAsync(ct);
    return inserted == 1 ? Results.StatusCode(201) : Results.Ok(new { duplicate = true });
});
app.Run();

sealed record PaidEvent(Guid Id, Guid OrderId, Guid Owner, string Type);
