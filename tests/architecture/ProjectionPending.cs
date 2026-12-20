internal static class ProjectionPending
{
    public static async Task Run()
    {
        await using var database = await WorkshopDatabase.Create();
        await using var connection = await database.OpenAsync();
        await OrderHistory.Create(connection);
        var receipt = OrderHistory.New(2, "Paid");
        await OrderHistory.Append(connection, receipt);
        await using var storefront = Lab.HttpBuilder().Build();
        storefront.MapGet("/history/{id}", async Task<IResult> (string id, int minimumVersion) =>
        {
            // The test endpoint is bound to the fixture shopper. Real apps take the owner from authentication.
            if (id != receipt.OrderId || minimumVersion != receipt.Version) return Results.NotFound();
            await using var readConnection = await database.OpenAsync();
            var history = await OrderHistory.Read(readConnection, receipt.Shopper, id);
            return history is null || history.Version < minimumVersion
                ? Results.Json(new { status = "Processing" }, statusCode: 202)
                : Results.Ok(new { history.Status });
        });
        await storefront.StartAsync();
        using var client = Lab.Client(storefront);
        var route = $"/history/{receipt.OrderId}?minimumVersion={receipt.Version}";
        using var pending = await client.GetAsync(route);
        var pendingBody = await pending.Content.ReadFromJsonAsync<HistoryStatus>();
        await OrderHistory.Replay(connection, 0, await OrderHistory.Watermark(connection));
        using var ready = await client.GetAsync(route);
        var readyBody = await ready.Content.ReadFromJsonAsync<HistoryStatus>();
        Lab.Check(pending.StatusCode == HttpStatusCode.Accepted && pendingBody?.Status == "Processing"
            && ready.StatusCode == HttpStatusCode.OK && readyBody?.Status == "Paid", "Pending state did not advance after catch up.");
        Console.WriteLine($"Receipt asks for version {receipt.Version}; no duplicate checkout sent");
        Console.WriteLine($"Before projection: HTTP {(int)pending.StatusCode} {pendingBody!.Status}");
        Console.WriteLine($"After projection:  HTTP {(int)ready.StatusCode} {readyBody!.Status}");
    }

    private sealed record HistoryStatus(string Status);
}
