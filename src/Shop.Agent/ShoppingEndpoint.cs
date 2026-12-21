using System.Diagnostics;
using Shop.Agent.Contracts;

namespace Shop.Agent;

internal static class ShoppingEndpoint
{
    public static async Task<IResult> Recommend(ShoppingRequest request, IShoppingRecommendations agent,
        ILogger<ShoppingRun> logger, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 500 || request.BudgetMinor is < 100 or > 100_000)
            return Results.BadRequest(new { message = "Enter a question and a budget between 1 and 1000 EUR." });

        var id = Guid.NewGuid().ToString("N");
        var started = Stopwatch.StartNew();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(50));
        try
        {
            var reply = await agent.Recommend(request, deadline.Token);
            return Results.Ok(reply with { Run = Record(reply.Status, reply) });
        }
        catch (AgentUnavailableException)
        {
            return Failure("provider_unavailable", "Shopping Assistant is temporarily unavailable.", 503);
        }
        catch (HttpRequestException)
        {
            return Failure("catalog_unavailable", "Shopping Assistant could not read the latest catalog.", 503);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Failure("deadline", "Shopping Assistant exceeded the request deadline.", 504);
        }
        catch (OperationCanceledException)
        {
            Record("cancelled");
            throw;
        }

        IResult Failure(string status, string message, int statusCode)
        {
            Record(status);
            return Results.Problem(message, statusCode: statusCode, extensions: new Dictionary<string, object?> { ["runId"] = id });
        }

        ShoppingRun Record(string status, ShoppingReply? reply = null)
        {
            var run = new ShoppingRun(id, started.ElapsedMilliseconds);
            logger.LogInformation("Shopping run {RunId} ended with {Status} in {ElapsedMs} ms ({ModelTurns} model turns, {CatalogCalls} Catalog tool calls)",
                run.Id, status, run.ElapsedMs, reply?.ModelTurns, reply?.Trace.Length);
            return run;
        }
    }
}
