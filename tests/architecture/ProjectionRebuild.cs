internal static class ProjectionRebuild
{
    public static async Task Run()
    {
        await using var database = await WorkshopDatabase.Create();
        await using var connection = await database.OpenAsync();
        await OrderHistory.Create(connection);
        await OrderHistory.Append(connection, OrderHistory.New(1, "Submitted"));
        await OrderHistory.Append(connection, OrderHistory.New(2, "Stock confirmed") with { OrderId = "second-order" });
        var startupWatermark = await OrderHistory.Watermark(connection);
        await OrderHistory.Replay(connection, 0, startupWatermark);
        await OrderHistory.Replay(connection, 0, startupWatermark, shadow: true);

        await OrderHistory.Append(connection, OrderHistory.New(3, "Paid"));
        var finalWatermark = await OrderHistory.Watermark(connection);
        await OrderHistory.Replay(connection, startupWatermark, finalWatermark);
        Lab.Check(!await OrderHistory.Equivalent(connection), "Stale shadow should differ before catch up.");
        await OrderHistory.Replay(connection, startupWatermark, finalWatermark, shadow: true);
        Lab.Check(await OrderHistory.Equivalent(connection), "Shadow and live must match before switching.");
        var selected = await OrderHistory.Read(connection, "student", "order-history", shadow: true);
        Lab.Check(selected is { Status: "Paid", Version: 3 }, "The shadow read is stale after cutover.");
        Console.WriteLine($"Shadow replay watermark: {startupWatermark} | final watermark: {finalWatermark}");
        Console.WriteLine("Compare before catch up: different | after catch up: equal");
        Console.WriteLine($"Shadow selected: {selected!.Status}, version {selected.Version}");
    }
}
