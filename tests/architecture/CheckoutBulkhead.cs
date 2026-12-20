internal static class CheckoutBulkhead
{
    public static async Task Run()
    {
        using var catalogSlots = new SemaphoreSlim(2);
        using var checkoutSlots = new SemaphoreSlim(1);
        var browsing = 0;
        var occupied = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var shop = Lab.HttpBuilder().Build();
        shop.MapGet("/catalog/items", async Task<IResult> (CancellationToken token) =>
        {
            if (!await catalogSlots.WaitAsync(0, token)) return Results.StatusCode(429);
            try
            {
                if (Interlocked.Increment(ref browsing) == 2) occupied.TrySetResult();
                await release.Task.WaitAsync(token);
                return Results.Ok(new[] { "Canyon Mug" });
            }
            finally { catalogSlots.Release(); }
        });
        shop.MapPost("/checkout", async Task<IResult> (CancellationToken token) =>
        {
            if (!await checkoutSlots.WaitAsync(0, token)) return Results.StatusCode(429);
            try { return Results.Ok(new { orderId = "demo-checkout" }); }
            finally { checkoutSlots.Release(); }
        });
        await shop.StartAsync();
        using var client = Lab.Client(shop);
        var first = client.GetAsync("/catalog/items");
        var second = client.GetAsync("/catalog/items");
        try
        {
            await occupied.Task.WaitAsync(TimeSpan.FromSeconds(5));
            using var excess = await client.GetAsync("/catalog/items");
            using var checkout = await client.PostAsync("/checkout", null);
            Lab.Check(excess.StatusCode == HttpStatusCode.TooManyRequests && checkout.StatusCode == HttpStatusCode.OK,
                "Saturated browsing must not reject checkout.");
            Console.WriteLine("Catalog: both browse permits occupied");
            Console.WriteLine($"Extra browse: HTTP {(int)excess.StatusCode} | checkout: HTTP {(int)checkout.StatusCode}");
        }
        finally
        {
            release.TrySetResult();
            using var firstResponse = await first;
            using var secondResponse = await second;
            Lab.Check(firstResponse.IsSuccessStatusCode && secondResponse.IsSuccessStatusCode, "Admitted browsing failed.");
        }
    }
}
