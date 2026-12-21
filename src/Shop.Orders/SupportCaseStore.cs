using System.Diagnostics;
using System.Text.Json;
using Npgsql;
using Shop.Messaging;

internal sealed class SupportCaseStore(NpgsqlDataSource data, IConfiguration configuration)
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
            );
            CREATE TABLE IF NOT EXISTS shop_support_analysis (
                case_id uuid PRIMARY KEY REFERENCES shop_support_cases(id),
                state text NOT NULL DEFAULT 'Queued' CHECK (state IN ('Queued','Running','Completed','Failed')),
                attempts integer NOT NULL DEFAULT 0 CHECK (attempts BETWEEN 0 AND 3),
                guidance text, provider text, model text, tool_calls integer
            );
            """);
        await schema.ExecuteNonQueryAsync(ct);
    }

    public async Task<SupportCase?> SubmitMissingShipment(string shopper, Guid orderId, CancellationToken ct)
    {
        await using (var connection = await data.OpenConnectionAsync(ct))
        {
            await using var tx = await connection.BeginTransactionAsync(ct);
            await using var command = CheckoutStorage.Command(connection, tx, """
                INSERT INTO shop_support_cases(id,order_id,order_status)
                SELECT $3,id,status FROM shop_orders
                WHERE owner=$1 AND id=$2 AND status='Shipped'
                ON CONFLICT (order_id) DO NOTHING RETURNING id
                """, shopper, orderId, Guid.NewGuid());
            if (await command.ExecuteScalarAsync(ct) is Guid caseId &&
                configuration.GetValue<bool>("SupportAnalysis:Enabled"))
            {
                await using var job = CheckoutStorage.Command(connection, tx,
                    "INSERT INTO shop_support_analysis(case_id) VALUES($1)", caseId);
                await job.ExecuteNonQueryAsync(ct);
                await OrderWorkflow.Enqueue(connection, tx,
                    new ShopEvent(Guid.NewGuid(), orderId, Broker.SupportAnalysisTopic, Activity.Current?.Id,
                        JsonSerializer.SerializeToElement(new SupportAnalysisRequest(caseId), Broker.Json)), ct);
            }
            await tx.CommitAsync(ct);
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

    public async Task<List<OperatorSupportCase>> ListOpen(CancellationToken ct)
    {
        await using var query = data.CreateCommand("""
            SELECT c.id,c.order_id,c.order_status,c.resolution,
                   a.state,a.attempts,a.guidance,a.provider,a.model,a.tool_calls
            FROM shop_support_cases c
            LEFT JOIN shop_support_analysis a ON a.case_id=c.id
            WHERE c.resolution IS NULL ORDER BY c.opened_at,c.id LIMIT 50
            """);
        await using var rows = await query.ExecuteReaderAsync(ct);
        var result = new List<OperatorSupportCase>();
        while (await rows.ReadAsync(ct))
        {
            var analysis = rows.IsDBNull(4) ? null : new SupportAnalysis(
                rows.GetString(4),rows.GetInt32(5),Text(rows,6),Text(rows,7),Text(rows,8),
                rows.IsDBNull(9) ? null : rows.GetInt32(9));
            result.Add(new(Read(rows),analysis));
        }
        return result;
    }

    public async Task<TransitionResult> Resolve(Guid caseId, string resolution, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var command = CheckoutStorage.Command(connection, null, """
            UPDATE shop_support_cases SET resolution=$2 WHERE id=$1 AND resolution IS NULL
            """, caseId, resolution);
        if (await command.ExecuteNonQueryAsync(ct) == 1) return TransitionResult.Changed;
        await using var lookup = CheckoutStorage.Command(connection, null, """
            SELECT 1 FROM shop_support_cases WHERE id=$1
            """, caseId);
        return await lookup.ExecuteScalarAsync(ct) is null ? TransitionResult.NotFound : TransitionResult.Invalid;
    }

    private static SupportCase Read(NpgsqlDataReader row) => new(row.GetGuid(0), row.GetGuid(1),
        row.GetString(2), Text(row,3));

    private static string? Text(NpgsqlDataReader row,int column) => row.IsDBNull(column) ? null : row.GetString(column);
}

internal sealed record SupportCase(Guid Id, Guid OrderId, string OrderStatus, string? Resolution);
internal sealed record SupportAnalysis(string State, int Attempts, string? Guidance, string? Provider, string? Model, int? ToolCalls);
internal sealed record OperatorSupportCase(SupportCase Case, SupportAnalysis? Analysis);
