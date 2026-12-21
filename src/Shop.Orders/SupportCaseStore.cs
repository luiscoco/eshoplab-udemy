using Npgsql;

internal sealed class SupportCaseStore(NpgsqlDataSource data)
{
    public async Task Initialize(CancellationToken ct)
    {
        await using var schema = data.CreateCommand("""
            CREATE TABLE IF NOT EXISTS shop_support_cases (
                id uuid PRIMARY KEY,
                order_id uuid NOT NULL UNIQUE REFERENCES shop_orders(id),
                order_status text NOT NULL,
                opened_at timestamptz NOT NULL DEFAULT now(),
                resolution text
            )
            """);
        await schema.ExecuteNonQueryAsync(ct);
    }

    public async Task<SupportCase?> SubmitMissingShipment(string shopper, Guid orderId, CancellationToken ct)
    {
        await using (var connection = await data.OpenConnectionAsync(ct))
        {
            await using var command = CheckoutStorage.Command(connection, null, """
                INSERT INTO shop_support_cases(id,order_id,order_status)
                SELECT $3,id,status FROM shop_orders
                WHERE owner=$1 AND id=$2 AND status='Shipped'
                ON CONFLICT (order_id) DO NOTHING
                """, shopper, orderId, Guid.NewGuid());
            await command.ExecuteNonQueryAsync(ct);
        }
        return await FindOwned(shopper, orderId, ct);
    }

    public async Task<SupportCase?> FindOwned(string shopper, Guid orderId, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = CheckoutStorage.Command(connection, null, """
            SELECT c.id,c.order_id,c.order_status,c.resolution FROM shop_support_cases c
            JOIN shop_orders o ON o.id=c.order_id
            WHERE o.owner=$1 AND o.id=$2
            """, shopper, orderId);
        await using var row = await command.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct) ? Read(row) : null;
    }

    private static SupportCase Read(NpgsqlDataReader row) => new(row.GetGuid(0), row.GetGuid(1),
        row.GetString(2), row.IsDBNull(3) ? null : row.GetString(3));
}

internal sealed record SupportCase(Guid Id, Guid OrderId, string OrderStatus, string? Resolution);
