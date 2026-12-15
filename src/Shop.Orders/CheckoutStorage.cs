using System.Text.Json;
using System.Diagnostics;
using Npgsql;
using Shop.Messaging;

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
            CREATE TABLE IF NOT EXISTS shop_outbox (
                id uuid PRIMARY KEY, order_id uuid NOT NULL REFERENCES shop_orders(id), topic text NOT NULL,
                sent_at timestamptz, trace_parent text, created_at timestamptz NOT NULL DEFAULT now()
            );
            ALTER TABLE shop_outbox ADD COLUMN IF NOT EXISTS payload jsonb;
            ALTER TABLE shop_orders ADD COLUMN IF NOT EXISTS validate_after timestamptz NOT NULL DEFAULT now();
            CREATE INDEX IF NOT EXISTS ix_shop_orders_due
                ON shop_orders(validate_after,id) WHERE status='Submitted';
            CREATE TABLE IF NOT EXISTS shop_order_transitions (
                sequence bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                order_id uuid NOT NULL REFERENCES shop_orders(id), status text NOT NULL,
                reason text, recorded_at timestamptz NOT NULL DEFAULT clock_timestamp(),
                UNIQUE(order_id, status)
            );
            INSERT INTO shop_order_transitions(order_id,status,reason)
            SELECT o.id,o.status,o.reason FROM shop_orders o
            WHERE NOT EXISTS (SELECT 1 FROM shop_order_transitions t WHERE t.order_id=o.id)
            ON CONFLICT DO NOTHING;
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
        ShippingAddress shipping, List<OrderLine> quote, bool decline, CancellationToken ct, int graceSeconds = 0)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        var id = Guid.NewGuid();
        await using var order = Command(connection, tx, """
            INSERT INTO shop_orders(id,owner,checkout_key,request_hash,basket_version,shipping,lines,decline,status,validate_after)
            VALUES($1,$2,$3,$4,$5,$6::jsonb,$7::jsonb,$8,'Submitted',now()+make_interval(secs => $9))
            ON CONFLICT(owner,checkout_key) DO NOTHING RETURNING id
            """, id, owner, key, hash, version, JsonSerializer.Serialize(shipping, Json),
            JsonSerializer.Serialize(quote, Json), decline, Math.Clamp(graceSeconds, 0, 45));
        if (await order.ExecuteScalarAsync(ct) is null)
            return await FindRequest(connection, tx, owner, key, ct)
                ?? throw new InvalidOperationException("The concurrent checkout request could not be loaded.");

        await RecordTransition(connection, tx, id, OrderStatus.Submitted, null, ct);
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
        // Both reads use the same snapshot so the current state and timeline agree.
        await using var tx = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        OrderView order;
        await using (var command = Command(connection, tx,
            "SELECT id,status,reason,lines::text FROM shop_orders WHERE owner=$1 AND id=$2", owner, id))
        await using (var rows = await command.ExecuteReaderAsync(ct))
        {
            if (!await rows.ReadAsync(ct)) return null;
            order = View(rows);
        }
        await using var history = Command(connection, tx,
            "SELECT status,reason,recorded_at FROM shop_order_transitions WHERE order_id=$1 ORDER BY sequence", id);
        await using var transitions = await history.ExecuteReaderAsync(ct);
        var result = new List<OrderTransition>();
        while (await transitions.ReadAsync(ct))
            result.Add(new(transitions.GetString(0), transitions.IsDBNull(1) ? null : transitions.GetString(1),
                transitions.GetDateTime(2)));
        return order with { History = result };
    }

    public Task<TransitionResult> Cancel(string owner, Guid id, CancellationToken ct) =>
        ChangeByRequest(owner, id, OrderStatus.Cancelled, ct);

    public Task<TransitionResult> Ship(Guid id, CancellationToken ct) =>
        ChangeByRequest(null, id, OrderStatus.Shipped, ct);

    private async Task<TransitionResult> ChangeByRequest(string? owner, Guid id, OrderStatus next, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await using var read = Command(connection, tx,
            "SELECT status,owner FROM shop_orders WHERE id=$1 AND ($2='' OR owner=$2) FOR UPDATE", id, owner ?? "");
        string status;
        string shopper;
        await using (var row = await read.ExecuteReaderAsync(ct))
        {
            if (!await row.ReadAsync(ct)) return TransitionResult.NotFound;
            status = row.GetString(0);
            shopper = row.GetString(1);
        }
        var current = Enum.Parse<OrderStatus>(status);
        if (current == next) return TransitionResult.Changed;
        if (!OrderLifecycle.CanChangeByRequest(current, next)) return TransitionResult.Invalid;
        var reason = next == OrderStatus.Cancelled ? "The shopper cancelled this order before validation." : null;
        await Move(connection, tx, id, current, next, reason, ct);
        if (next == OrderStatus.Shipped)
            await OrderWorkflow.Enqueue(connection, tx, new ShopEvent(Guid.NewGuid(), id, Broker.ShippedTopic,
                System.Diagnostics.Activity.Current?.Id, JsonSerializer.SerializeToElement(new ShippedOrder(shopper), Json)), ct);
        await tx.CommitAsync(ct);
        return TransitionResult.Changed;
    }

    internal static async Task Move(NpgsqlConnection connection, NpgsqlTransaction tx, Guid id, OrderStatus current,
        OrderStatus next, string? reason, CancellationToken ct)
    {
        if (!OrderLifecycle.CanMove(current, next))
            throw new InvalidOperationException($"The order cannot move from {current} to {next}.");
        await using var update = Command(connection, tx,
            "UPDATE shop_orders SET status=$2,reason=NULLIF($3,'') WHERE id=$1 AND status=$4",
            id, next.ToString(), reason ?? "", current.ToString());
        if (await update.ExecuteNonQueryAsync(ct) != 1)
            throw new InvalidOperationException("The order changed before its transition could be recorded.");
        await RecordTransition(connection, tx, id, next, reason, ct);
    }

    private static async Task RecordTransition(NpgsqlConnection connection, NpgsqlTransaction tx, Guid id,
        OrderStatus status, string? reason, CancellationToken ct)
    {
        await using var entry = Command(connection, tx,
            "INSERT INTO shop_order_transitions(order_id,status,reason) VALUES($1,$2,NULLIF($3,''))",
            id, status.ToString(), reason ?? "");
        await entry.ExecuteNonQueryAsync(ct);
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

    public async Task<List<OrderView>> ListForShipping(CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var query = Command(connection, null,
            "SELECT id,status,reason,lines::text FROM shop_orders WHERE status='Paid' ORDER BY created_at,id LIMIT 50");
        await using var rows = await query.ExecuteReaderAsync(ct);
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
    public IReadOnlyList<OrderTransition> History { get; init; } = [];
    public long TotalMinor => Lines.Sum(item => item.Quantity * (long)item.PriceMinor);
}
