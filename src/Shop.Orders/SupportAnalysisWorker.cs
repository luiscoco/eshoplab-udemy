using System.Text.Json;
using Npgsql;
using RabbitMQ.Client;
using Shop.Agent.Contracts;
using Shop.Messaging;

internal sealed class SupportAnalysisWorker(NpgsqlDataSource data, HttpClient agent,
    IConfiguration configuration, ILogger<SupportAnalysisWorker> log)
    : MessageWorker(configuration, log, Broker.SupportAnalysisQueue)
{
    protected override async Task Handle(IChannel channel, ShopEvent message, CancellationToken ct)
    {
        if (message.Topic != Broker.SupportAnalysisTopic) throw new InvalidDataException("Unexpected analysis event.");
        var caseId = message.Read<SupportAnalysisRequest>().CaseId;
        if (caseId == Guid.Empty) throw new InvalidDataException("The analysis event has no case.");

        await using var connection = await data.OpenConnectionAsync(ct);
        var lockKey = $"support-analysis:{caseId:D}";
        await using (var acquire = CheckoutStorage.Command(connection, null,
            "SELECT pg_advisory_lock(hashtextextended($1,0))", lockKey))
            await acquire.ExecuteNonQueryAsync(ct);
        try
        {
            var claim = await Begin(connection, caseId, message.OrderId, ct);
            if (claim is null) return;

            OrderHelpReply reply;
            try
            {
                var facts = new OrderHelpRequest(claim.OrderStatus, "next_step");
                using var response = await agent.PostAsJsonAsync("/api/v1/order-help", facts, ct);
                response.EnsureSuccessStatusCode();
                reply = await response.Content.ReadFromJsonAsync<OrderHelpReply>(ct)
                    ?? throw new JsonException("The agent supplied no result.");
                if (reply is not { Provider: "OpenAI Agents SDK", Guidance: "review_shipment",
                                   ToolCalls: 1, ModelTurns: >= 2 and <= 3 } ||
                    string.IsNullOrWhiteSpace(reply.Model) || reply.Model.Length > 100)
                    throw new JsonException("The analysis did not match the shipped case.");
            }
            catch (Exception error) when (!ct.IsCancellationRequested &&
                error is HttpRequestException or JsonException or OperationCanceledException)
            {
                await Fail(connection, caseId, claim.Attempt, ct);
                if (claim.Attempt < 3) throw new HttpRequestException("The analysis will retry.");
                log.LogWarning("Support analysis for case {CaseId} exhausted three attempts.", caseId);
                return;
            }
            await using var save = CheckoutStorage.Command(connection,null,"""
                UPDATE shop_support_analysis SET state='Completed',guidance=$2,provider=$3,model=$4,tool_calls=$5
                WHERE case_id=$1 AND state='Running'
                """, caseId, reply.Guidance, reply.Provider, reply.Model, reply.ToolCalls);
            await save.ExecuteNonQueryAsync(ct);
        }
        finally
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await using var release = CheckoutStorage.Command(connection, null,
                "SELECT pg_advisory_unlock(hashtextextended($1,0))", lockKey);
            await release.ExecuteNonQueryAsync(timeout.Token);
        }
    }

    private static async Task<AnalysisClaim?> Begin(NpgsqlConnection connection, Guid caseId, Guid orderId, CancellationToken ct)
    {
        await using var claim = CheckoutStorage.Command(connection, null, """
            UPDATE shop_support_analysis a
            SET state=CASE WHEN a.attempts=3 THEN 'Failed' ELSE 'Running' END,
                attempts=LEAST(a.attempts+1,3)
            FROM shop_support_cases c
            WHERE a.case_id=$1 AND c.id=a.case_id AND c.order_id=$2 AND a.state IN ('Queued','Running')
            RETURNING a.state,a.attempts,c.order_status
            """, caseId, orderId);
        await using var row = await claim.ExecuteReaderAsync(ct);
        if (!await row.ReadAsync(ct) || row.GetString(0) != "Running") return null;
        return new(row.GetInt32(1), row.GetString(2));
    }

    private static async Task Fail(NpgsqlConnection connection, Guid caseId, int attempt, CancellationToken ct)
    {
        await using var failed = CheckoutStorage.Command(connection, null,
            "UPDATE shop_support_analysis SET state=$2 WHERE case_id=$1 AND state='Running'",
            caseId, attempt < 3 ? "Queued" : "Failed");
        await failed.ExecuteNonQueryAsync(ct);
    }

    private sealed record AnalysisClaim(int Attempt, string OrderStatus);
}
