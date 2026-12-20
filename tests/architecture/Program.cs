var workshops = new Dictionary<string, Func<Task>>(StringComparer.Ordinal)
{
    ["35-01"] = SagaCoordination.Run,
    ["35-02"] = SagaTimeout.Run,
    ["35-03"] = SagaCompensation.Run,
    ["35-04"] = SagaReconciliation.Run,
    ["36-01"] = HttpBudget.Run,
    ["36-02"] = CatalogBreaker.Run,
    ["36-03"] = CheckoutBulkhead.Run,
    ["36-04"] = RabbitBacklog.Run,
    ["37-01"] = OrderHistory.Run,
    ["37-02"] = ProjectionOrdering.Run,
    ["37-03"] = ProjectionRebuild.Run,
    ["37-04"] = ProjectionPending.Run,
    ["38-01"] = CatalogContract.Run,
    ["38-02"] = EventEvolution.Run,
    ["38-03"] = ExpandContract.Run,
    ["39-01"] = CatalogStrangler.Run,
    ["39-02"] = CatalogCanary.Run,
    ["39-03"] = ProductionReadiness.Run,
};
if (args.Length == 0 || args.Any(id => !workshops.ContainsKey(id)))
{
    Console.Error.WriteLine("Specify a workshop identifier from workshops.json.");
    return 2;
}
foreach (var id in args)
{
    Console.WriteLine($"BEGIN {id}");
    await workshops[id]();
    Console.WriteLine($"PASS {id}");
}
return 0;
