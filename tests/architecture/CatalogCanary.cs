using System.Diagnostics;

internal static class CatalogCanary
{
    public static async Task Run()
    {
        await using var gateway = await GatewayWorkshop.Start(canary: true);
        gateway.Exposure = 10;
        var healthy = await Sample(gateway.Client);
        Lab.Check(healthy.Candidate == 10 && healthy.CandidateErrors == 0 && healthy.Legacy == 90, "Unexpected healthy cohort routing.");
        gateway.CandidateUnavailable = true;
        var failed = await Sample(gateway.Client);
        Lab.Check(failed.CandidateErrors == 10 && failed.LegacyErrors == 0, "The canary did not isolate the failure.");
        gateway.Exposure = 0;
        var restored = await Sample(gateway.Client);
        Lab.Check(restored.Legacy == 100 && restored.Candidate == 0 && restored.LegacyErrors == 0, "Rollback did not restore the legacy route.");
        Console.WriteLine($"Healthy routing: candidate {healthy.Candidate}/100 | legacy {healthy.Legacy}/100");
        Console.WriteLine($"Healthy means: candidate {healthy.CandidateMean:F1} ms | legacy {healthy.LegacyMean:F1} ms");
        Console.WriteLine($"Failing cohort: candidate errors {failed.CandidateErrors} | legacy errors {failed.LegacyErrors}");
        Console.WriteLine($"Rollback sample: candidate {restored.Candidate} | legacy {restored.Legacy}");
    }

    public static async Task<SampleResult> Sample(HttpClient client)
    {
        var candidate = 0;
        var candidateErrors = 0;
        var legacy = 0;
        var legacyErrors = 0;
        double legacyMillis = 0, candidateMillis = 0;
        for (var bucket = 0; bucket < 100; bucket++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/catalog/items/canyon-mug");
            request.Headers.Add("X-Workshop-Shopper", bucket.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var clock = Stopwatch.StartNew();
            using var response = await client.SendAsync(request);
            switch (GatewayWorkshop.Backend(response))
            {
                case "candidate":
                    candidate++;
                    candidateMillis += clock.Elapsed.TotalMilliseconds;
                    if (!response.IsSuccessStatusCode) candidateErrors++;
                    break;
                case "legacy":
                    legacy++;
                    legacyMillis += clock.Elapsed.TotalMilliseconds;
                    if (!response.IsSuccessStatusCode) legacyErrors++;
                    break;
                default: throw new InvalidOperationException("Unknown gateway backend.");
            }
        }
        return new(candidate, legacy, candidateErrors, legacyErrors,
            candidate == 0 ? 0 : candidateMillis / candidate, legacy == 0 ? 0 : legacyMillis / legacy);
    }

    public sealed record SampleResult(int Candidate, int Legacy, int CandidateErrors, int LegacyErrors, double CandidateMean, double LegacyMean);
}
