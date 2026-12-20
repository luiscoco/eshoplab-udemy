using System.Diagnostics;

internal static class HttpBudget
{
    public static async Task Run()
    {
        var calls = 0;
        await using var catalog = Lab.HttpBuilder().Build();
        catalog.MapGet("/catalog/items", async (CancellationToken cancellation) =>
        {
            Interlocked.Increment(ref calls);
            await Task.Delay(TimeSpan.FromSeconds(4), cancellation);
            return Results.Ok(Array.Empty<string>());
        });
        await catalog.StartAsync();
        using var client = Lab.Client(catalog);
        var policy = new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddTimeout(TimeSpan.FromMilliseconds(1400))
            .AddRetry(new RetryStrategyOptions<HttpResponseMessage>
            {
                MaxRetryAttempts = 1,
                Delay = TimeSpan.FromMilliseconds(60),
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>().Handle<TimeoutRejectedException>(),
            })
            .AddTimeout(TimeSpan.FromMilliseconds(450))
            .Build();
        var timer = Stopwatch.StartNew();
        var timedOut = false;
        try
        {
            using var response = await policy.ExecuteAsync(async token => await client.GetAsync("/catalog/items", token));
        }
        catch (TimeoutRejectedException) { timedOut = true; }
        Lab.Check(timedOut && calls == 2 && timer.Elapsed < TimeSpan.FromSeconds(2.5), "Unexpected retry budget or call count.");
        Console.WriteLine($"Catalog GET: {calls} upstream attempts; one retry maximum");
        Console.WriteLine($"Outcome: timed out after {timer.ElapsedMilliseconds} ms (total budget 1400 ms)");
    }
}
