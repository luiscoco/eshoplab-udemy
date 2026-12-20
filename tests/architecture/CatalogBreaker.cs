internal static class CatalogBreaker
{
    public static async Task Run()
    {
        var calls = 0;
        var available = false;
        await using var catalog = Lab.HttpBuilder().Build();
        catalog.MapGet("/catalog/items", () =>
        {
            Interlocked.Increment(ref calls);
            return Volatile.Read(ref available) ? Results.Ok(new[] { "Canyon Mug" }) : Results.StatusCode(503);
        });
        await catalog.StartAsync();
        using var client = Lab.Client(catalog);
        var window = TimeSpan.FromSeconds(1);
        var policy = new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
            {
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>().HandleResult(r => r.StatusCode == HttpStatusCode.ServiceUnavailable),
                FailureRatio = 1,
                MinimumThroughput = 2,
                SamplingDuration = TimeSpan.FromSeconds(5),
                BreakDuration = window,
            })
            .Build();

        async Task<HttpStatusCode> Read()
        {
            using var response = await policy.ExecuteAsync(async token => await client.GetAsync("/catalog/items", token));
            return response.StatusCode;
        }

        Lab.Check(await Read() == HttpStatusCode.ServiceUnavailable && await Read() == HttpStatusCode.ServiceUnavailable,
            "Catalog must return two errors before opening the circuit.");
        var skipped = false;
        try { await Read(); }
        catch (BrokenCircuitException) { skipped = true; }
        var outageCalls = calls;
        Lab.Check(skipped && outageCalls == 2, "Open circuit should skip the upstream.");
        Volatile.Write(ref available, true);
        await Task.Delay(window + TimeSpan.FromMilliseconds(100));
        Lab.Check(await Read() == HttpStatusCode.OK && await Read() == HttpStatusCode.OK && calls == 4,
            "Probe must succeed and close the circuit.");
        Console.WriteLine($"Outage: {outageCalls} upstream calls returned HTTP 503");
        Console.WriteLine("Open circuit: 1 request skipped; upstream count stayed at 2");
        Console.WriteLine("Recovery probe and next request: HTTP 200");
    }
}
