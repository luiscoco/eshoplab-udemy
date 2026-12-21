using Npgsql;

namespace Shop.Webhooks;

internal sealed class WebhookStore(NpgsqlDataSource data)
{
    public async Task Initialize(CancellationToken ct)
    {
        await using var schema = data.CreateCommand("""
            CREATE TABLE IF NOT EXISTS webhook_subscriptions (
                id uuid PRIMARY KEY, owner uuid NOT NULL, destination text NOT NULL,
                enabled boolean NOT NULL DEFAULT true
            );
            CREATE TABLE IF NOT EXISTS webhook_deliveries (
                subscription_id uuid NOT NULL REFERENCES webhook_subscriptions(id),
                event_id uuid NOT NULL, order_id uuid NOT NULL,
                attempts integer NOT NULL, state text NOT NULL, http_status integer,
                updated_at timestamptz NOT NULL DEFAULT clock_timestamp(),
                PRIMARY KEY(subscription_id,event_id)
            );
            ALTER TABLE webhook_subscriptions ADD COLUMN IF NOT EXISTS destination_key text NOT NULL DEFAULT 'local';
            ALTER TABLE webhook_subscriptions ADD COLUMN IF NOT EXISTS event_type text NOT NULL DEFAULT 'order.paid';
            ALTER TABLE webhook_subscriptions DROP CONSTRAINT IF EXISTS webhook_subscriptions_owner_key;
            CREATE UNIQUE INDEX IF NOT EXISTS webhook_subscription_selection
                ON webhook_subscriptions(owner,destination_key,event_type);
            """);
        await schema.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<Subscription>> Find(Guid owner, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var matches = new List<(Guid Id, string Destination, string Key, string Type)>();
        await using (var query = Command(connection, tx,
            """
            SELECT id,destination,destination_key,event_type FROM webhook_subscriptions
            WHERE owner=$1 AND enabled ORDER BY destination_key,event_type
            """, owner))
        await using (var row = await query.ExecuteReaderAsync(ct))
        {
            while (await row.ReadAsync(ct))
                matches.Add((row.GetGuid(0), row.GetString(1), row.GetString(2), row.GetString(3)));
        }
        var result = new List<Subscription>();
        foreach (var subscription in matches)
        {
            await using var deliveries = Command(connection, tx, """
                SELECT event_id,order_id,attempts,state,http_status FROM webhook_deliveries WHERE subscription_id=$1
                ORDER BY updated_at DESC LIMIT 20
                """, subscription.Id);
            await using var rows = await deliveries.ExecuteReaderAsync(ct);
            var history = new List<Delivery>();
            while (await rows.ReadAsync(ct))
                history.Add(new(rows.GetGuid(0), rows.GetGuid(1), rows.GetInt32(2), rows.GetString(3),
                    rows.IsDBNull(4) ? null : rows.GetInt32(4)));
            result.Add(new(subscription.Id, subscription.Destination, subscription.Key, subscription.Type, history));
        }
        return result;
    }

    public async Task<DeliveryDetail?> FindDelivery(Guid owner, Guid subscriptionId, Guid eventId, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null, """
            WITH selected AS (
                SELECT s.owner,s.event_type,d.event_id
                FROM webhook_subscriptions s JOIN webhook_deliveries d ON d.subscription_id=s.id
                WHERE s.owner=$1 AND s.enabled AND s.id=$2 AND d.event_id=$3
            )
            SELECT d.event_id,d.order_id,s.destination_key,s.event_type,d.attempts,d.state,d.http_status,s.id
            FROM selected
            JOIN webhook_subscriptions s ON s.owner=selected.owner AND s.event_type=selected.event_type AND s.enabled
            JOIN webhook_deliveries d ON d.subscription_id=s.id AND d.event_id=selected.event_id
            ORDER BY (s.id=$2) DESC,s.destination_key
            """, owner, subscriptionId, eventId);
        await using var row = await command.ExecuteReaderAsync(ct);
        if (!await row.ReadAsync(ct)) return null;
        var related = new List<ReceiverOutcome>();
        var detail = new DeliveryDetail(row.GetGuid(0), row.GetGuid(1), row.GetString(2),
            row.GetString(3), row.GetInt32(4), row.GetString(5), row.IsDBNull(6) ? null : row.GetInt32(6), related);
        while (await row.ReadAsync(ct))
            related.Add(new(row.GetGuid(7), row.GetString(2), row.GetInt32(4), row.GetString(5),
                row.IsDBNull(6) ? null : row.GetInt32(6)));
        return detail;
    }

    public async Task<Subscription> Register(Guid owner, string destination, string destinationKey, string eventType,
        CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null, """
            INSERT INTO webhook_subscriptions(id,owner,destination,destination_key,event_type) VALUES($1,$2,$3,$4,$5)
            ON CONFLICT(owner,destination_key,event_type)
            DO UPDATE SET enabled=true,destination=EXCLUDED.destination RETURNING id
            """, Guid.NewGuid(), owner, destination, destinationKey, eventType);
        return new((Guid)(await command.ExecuteScalarAsync(ct))!, destination, destinationKey, eventType, []);
    }

    public async Task<bool> Remove(Guid owner, Guid id, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null,
            "UPDATE webhook_subscriptions SET enabled=false WHERE owner=$1 AND id=$2", owner, id);
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<IReadOnlyList<DeliveryTarget>> Targets(Guid owner, string eventType, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null, """
            SELECT id,destination_key FROM webhook_subscriptions WHERE owner=$1 AND event_type=$2 AND enabled
            ORDER BY destination_key
            """, owner, eventType);
        await using var row = await command.ExecuteReaderAsync(ct);
        var targets = new List<DeliveryTarget>();
        while (await row.ReadAsync(ct)) targets.Add(new(row.GetGuid(0), row.GetString(1)));
        return targets;
    }

    public async Task<DeliveryAttempt?> Begin(Guid id, Guid eventId, Guid orderId, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = Command(connection, null, """
            INSERT INTO webhook_deliveries(subscription_id,event_id,order_id,attempts,state)
            SELECT id,$2,$3,1,'Sending' FROM webhook_subscriptions WHERE id=$1 AND enabled
            ON CONFLICT(subscription_id,event_id) DO UPDATE
            SET attempts=webhook_deliveries.attempts+1,state='Sending',updated_at=clock_timestamp()
            WHERE webhook_deliveries.state IN ('Sending','Retrying')
            RETURNING subscription_id,attempts
            """, id, eventId, orderId);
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
internal sealed record DeliveryTarget(Guid Id, string Key);
internal sealed record Subscription(Guid Id, string Destination, string DestinationKey, string EventType,
    IReadOnlyList<Delivery> Deliveries);
internal sealed record Delivery(Guid EventId, Guid OrderId, int Attempts, string State, int? HttpStatus);
internal sealed record DeliveryDetail(Guid EventId, Guid OrderId, string DestinationKey, string EventType,
    int Attempts, string State, int? HttpStatus, IReadOnlyList<ReceiverOutcome> Related);
internal sealed record ReceiverOutcome(Guid SubscriptionId, string DestinationKey, int Attempts, string State, int? HttpStatus);
