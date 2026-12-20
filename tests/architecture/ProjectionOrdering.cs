internal static class ProjectionOrdering
{
    public static async Task Run()
    {
        await using var database = await WorkshopDatabase.Create();
        await using var connection = await database.OpenAsync();
        await OrderHistory.Create(connection);
        var paid = OrderHistory.New(3, "Paid");
        var initial = await OrderHistory.Project(connection, paid);
        var duplicate = await OrderHistory.Project(connection, paid);
        var stale = await OrderHistory.Project(connection, OrderHistory.New(1, "Submitted"));
        var final = await OrderHistory.Read(connection, paid.Shopper, paid.OrderId);
        Lab.Check(initial == 1 && duplicate == 0 && stale == 0 && final is { Status: "Paid", Version: 3 },
            "Duplicate or stale version changed the read model.");
        Console.WriteLine($"Rows affected: Paid v3 = {initial}; duplicate v3 = {duplicate}; stale v1 = {stale}");
        Console.WriteLine($"Stored order summary: {final!.Status}, version {final.Version}");
    }
}
