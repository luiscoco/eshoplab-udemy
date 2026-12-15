using Npgsql;

namespace Shop.Webhooks;

internal sealed class WebhookStore(NpgsqlDataSource data)
{
    public async Task Initialize(CancellationToken ct)
    {
        await using var schema = data.CreateCommand("""
            CREATE TABLE IF NOT EXISTS webhook_subscriptions (
                id uuid PRIMARY KEY, owner uuid NOT NULL UNIQUE, destination text NOT NULL,
                enabled boolean NOT NULL DEFAULT true
            );
            CREATE TABLE IF NOT EXISTS webhook_deliveries (
                subscription_id uuid NOT NULL REFERENCES webhook_subscriptions(id),
                event_id uuid NOT NULL, order_id uuid NOT NULL,
                attempts integer NOT NULL, state text NOT NULL, http_status integer,
                updated_at timestamptz NOT NULL DEFAULT clock_timestamp(),
                PRIMARY KEY(subscription_id,event_id)
            );
            """);
        await schema.ExecuteNonQueryAsync(ct);
    }

    public async Task<Subscription?> Find(Guid owner, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        Guid id;
        string destination;
        await using (var query = Command(connection, tx,
            "SELECT id,destination FROM webhook_subscriptions WHERE owner=$1 AND enabled", owner))
        await using (var row = await query.ExecuteReaderAsync(ct))
        {
            if (!await row.ReadAsync(ct)) return null;
            id = row.GetGuid(0);
            destination = row.GetString(1);
        }
        await using var deliveries = Command(connection, tx, """
            SELECT event_id,order_id,attempts,state,http_status FROM webhook_deliveries WHERE subscription_id=$1
            ORDER BY updated_at DESC LIMIT 20
            """, id);
        await using var rows = await deliveries.ExecuteReaderAsync(ct);
        var result = new List<Delivery>();
        while (await rows.ReadAsync(ct))
            result.Add(new(rows.GetGuid(0), rows.GetGuid(1), rows.GetInt32(2), rows.GetString(3),
                rows.IsDBNull(4) ? null : rows.GetInt32(4)));
        return new(id, destination, result);
    }

    public async Task<Subscription> Register(Guid owner, string destination, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null, """
            INSERT INTO webhook_subscriptions(id,owner,destination) VALUES($1,$2,$3)
            ON CONFLICT(owner) DO UPDATE SET enabled=true,destination=EXCLUDED.destination RETURNING id
            """, Guid.NewGuid(), owner, destination);
        return new((Guid)(await command.ExecuteScalarAsync(ct))!, destination, []);
    }

    public async Task<bool> Remove(Guid owner, Guid id, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null,
            "UPDATE webhook_subscriptions SET enabled=false WHERE owner=$1 AND id=$2", owner, id);
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<DeliveryAttempt?> Begin(Guid owner, Guid eventId, Guid orderId, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null, """
            INSERT INTO webhook_deliveries(subscription_id,event_id,order_id,attempts,state)
            SELECT id,$2,$3,1,'Sending' FROM webhook_subscriptions WHERE owner=$1 AND enabled
            ON CONFLICT(subscription_id,event_id) DO UPDATE
            SET attempts=webhook_deliveries.attempts+1,state='Sending',updated_at=clock_timestamp()
            WHERE webhook_deliveries.state IN ('Sending','Retrying')
            RETURNING subscription_id,attempts
            """, owner, eventId, orderId);
        await using var row = await command.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct) ? new(row.GetGuid(0), row.GetInt32(1)) : null;
    }

    public async Task Finish(DeliveryAttempt attempt, Guid eventId, string state, int? status, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null, """
            UPDATE webhook_deliveries SET state=$4,http_status=NULLIF($5,0),updated_at=clock_timestamp()
            WHERE subscription_id=$1 AND event_id=$2 AND attempts=$3
            """, attempt.SubscriptionId, eventId, attempt.Number, state, status ?? 0);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static NpgsqlCommand Command(NpgsqlConnection connection, NpgsqlTransaction? tx, string text, params object[] values)
    {
        var command = new NpgsqlCommand(text, connection, tx);
        foreach (var value in values) command.Parameters.AddWithValue(value);
        return command;
    }
}

internal sealed record DeliveryAttempt(Guid SubscriptionId, int Number);
internal sealed record Subscription(Guid Id, string Destination, IReadOnlyList<Delivery> Deliveries);
internal sealed record Delivery(Guid EventId, Guid OrderId, int Attempts, string State, int? HttpStatus);
