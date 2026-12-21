using System.Diagnostics.Metrics;

namespace Shop.Storefront;

internal sealed class ShoppingRolloutSignals
{
    internal const string MeterName = "Shop.Storefront.ShoppingRollout";
    private readonly Counter<long> _decisions;
    private readonly Counter<long> _outcomes;
    private readonly Histogram<double> _latency;
    private readonly ILogger<ShoppingRolloutSignals> _log;

    public ShoppingRolloutSignals(IMeterFactory meters, ILogger<ShoppingRolloutSignals> log)
    {
        _log = log;
        var meter = meters.Create(MeterName);
        _decisions = meter.CreateCounter<long>("shop.shopping.rollout.decisions", "{decision}");
        _outcomes = meter.CreateCounter<long>("shop.shopping.rollout.outcomes", "{call}");
        _latency = meter.CreateHistogram<double>("shop.shopping.rollout.duration", "ms");
    }

    internal void Decided(string operation, string decision)
    {
        _decisions.Add(1, new("operation", operation), new("decision", decision));
        _log.LogInformation("Shopping rollout decision {Operation} {Decision}", operation, decision);
    }

    internal void Finished(string operation, string outcome, long elapsedMs)
    {
        _outcomes.Add(1, new("operation", operation), new("outcome", outcome));
        _latency.Record(elapsedMs, new("operation", operation), new("outcome", outcome));
        _log.LogInformation("Shopping rollout result {Operation} {Outcome} {ElapsedMs} ms", operation, outcome, elapsedMs);
    }
}
