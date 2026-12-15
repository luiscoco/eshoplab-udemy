using System.Text.Json;
using System.Diagnostics;
using Npgsql;

internal sealed class CheckoutStorage(NpgsqlDataSource data)
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task Initialize(CancellationToken ct)
    {
        await using var schema = data.CreateCommand("""
            CREATE TABLE IF NOT EXISTS shop_orders (
                id uuid PRIMARY KEY, owner text NOT NULL, checkout_key uuid NOT NULL, request_hash text NOT NULL,
                basket_version text NOT NULL, shipping jsonb NOT NULL, lines jsonb NOT NULL,
                decline boolean NOT NULL, status text NOT NULL, reason text, created_at timestamptz NOT NULL DEFAULT now(),
                UNIQUE(owner, checkout_key)
            );
            CREATE TABLE IF NOT EXISTS shop_webhook_subscriptions(owner text PRIMARY KEY);
            CREATE TABLE IF NOT EXISTS shop_outbox (
                id uuid PRIMARY KEY, order_id uuid NOT NULL REFERENCES shop_orders(id), topic text NOT NULL,
                sent_at timestamptz, trace_parent text, created_at timestamptz NOT NULL DEFAULT now()
            );
            """);
        await schema.ExecuteNonQueryAsync(ct);
    }

    public async Task<CheckoutReceipt?> FindRequest(string owner, Guid key, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        return await FindRequest(connection, null, owner, key, ct);
    }

    private static async Task<CheckoutReceipt?> FindRequest(NpgsqlConnection connection, NpgsqlTransaction? tx,
        string owner, Guid key, CancellationToken ct)
    {
        await using var command = Command(connection, tx,
            "SELECT id, request_hash FROM shop_orders WHERE owner=$1 AND checkout_key=$2", owner, key);
        await using var rows = await command.ExecuteReaderAsync(ct);
        return await rows.ReadAsync(ct) ? new CheckoutReceipt(rows.GetGuid(0), rows.GetString(1)) : null;
    }

    public async Task<CheckoutReceipt> Insert(string owner, Guid key, string hash, string version,
        ShippingAddress shipping, List<OrderLine> quote, bool decline, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        var id = Guid.NewGuid();
        await using var order = Command(connection, tx, """
            INSERT INTO shop_orders(id,owner,checkout_key,request_hash,basket_version,shipping,lines,decline,status)
            VALUES($1,$2,$3,$4,$5,$6::jsonb,$7::jsonb,$8,'Submitted')
            ON CONFLICT(owner,checkout_key) DO NOTHING RETURNING id
            """, id, owner, key, hash, version, JsonSerializer.Serialize(shipping, Json),
            JsonSerializer.Serialize(quote, Json), decline);
        if (await order.ExecuteScalarAsync(ct) is null)
            return await FindRequest(connection, tx, owner, key, ct)
                ?? throw new InvalidOperationException("The concurrent checkout request could not be loaded.");

        await using var outgoing = Command(connection, tx,
            "INSERT INTO shop_outbox(id,order_id,topic,trace_parent) VALUES($1,$2,'orders.submitted.v1',NULLIF($3,''))",
            Guid.NewGuid(), id, Activity.Current?.Id ?? "");
        await outgoing.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        return new CheckoutReceipt(id, hash);
    }

    public async Task<OrderView?> Find(string owner, Guid id, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null,
            "SELECT id,status,reason,lines::text FROM shop_orders WHERE owner=$1 AND id=$2", owner, id);
        await using var rows = await command.ExecuteReaderAsync(ct);
        return await rows.ReadAsync(ct) ? View(rows) : null;
    }

    public async Task<List<OrderView>> List(string owner, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null,
            "SELECT id,status,reason,lines::text FROM shop_orders WHERE owner=$1 ORDER BY created_at DESC LIMIT 50", owner);
        await using var rows = await command.ExecuteReaderAsync(ct);
        var result = new List<OrderView>();
        while (await rows.ReadAsync(ct)) result.Add(View(rows));
        return result;
    }

    private static OrderView View(NpgsqlDataReader row) => new(row.GetGuid(0), row.GetString(1),
        row.IsDBNull(2) ? null : row.GetString(2), JsonSerializer.Deserialize<OrderLine[]>(row.GetString(3), Json)!);

    internal static NpgsqlCommand Command(NpgsqlConnection connection, NpgsqlTransaction? tx, string sql, params object[] values)
    {
        var command = new NpgsqlCommand(sql, connection, tx);
        foreach (var value in values) command.Parameters.AddWithValue(value);
        return command;
    }
}

internal sealed record ShippingAddress(string Recipient, string Street, string City, string PostalCode, string CountryCode)
{
    public ShippingAddress? Normalize()
    {
        var values = new[] { Recipient, Street, City, PostalCode, CountryCode };
        if (values.Any(value => string.IsNullOrWhiteSpace(value) || value.Length > 150)) return null;
        var country = CountryCode.Trim().ToUpperInvariant();
        if (country is not ("ES" or "FR" or "DE" or "IT" or "PT" or "NL" or "IE")) return null;
        return new(Recipient.Trim(), Street.Trim(), City.Trim(), PostalCode.Trim(), country);
    }
}

internal sealed record CheckoutReceipt(Guid Id, string RequestHash);
internal sealed record OrderLine(Guid ProductId, string Name, int Quantity, int PriceMinor, string Currency);
internal sealed record OrderView(Guid Id, string Status, string? Reason, OrderLine[] Lines)
{
    public long TotalMinor => Lines.Sum(item => item.Quantity * (long)item.PriceMinor);
}
