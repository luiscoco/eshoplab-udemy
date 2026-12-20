internal static class CatalogContract
{
    public static async Task Run()
    {
        await using var catalog = Lab.HttpBuilder().Build();
        catalog.MapGet("/current/items/canyon-mug", () => new { id = "canyon-mug", name = "Canyon Mug", price = 14.90m });
        catalog.MapGet("/additive/items/canyon-mug", () => new { id = "canyon-mug", name = "Canyon Mug", price = 14.90m, brand = "Canyon" });
        catalog.MapGet("/breaking/items/canyon-mug", () => new { id = "canyon-mug", name = "Canyon Mug", cost = 14.90m });
        await catalog.StartAsync();
        using var client = Lab.Client(catalog);
        Lab.Check(await Verify(client, "current") is null, "The baseline provider should satisfy the consumer.");
        Lab.Check(await Verify(client, "additive") is null, "The new optional field should preserve the contract.");
        var breaking = await Verify(client, "breaking");
        Lab.Check(breaking == "price must be a JSON number", "The contract should catch the renamed price.");
        Console.WriteLine("Current provider: PASS | additive provider: PASS");
        Console.WriteLine($"Breaking provider blocked: {breaking}");
    }

    private static async Task<string?> Verify(HttpClient client, string provider)
    {
        using var response = await client.GetAsync($"/{provider}/items/canyon-mug");
        if (!response.IsSuccessStatusCode) return "Product must be readable";
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
        var product = json.RootElement;
        foreach (var field in new[] { "id", "name" })
            if (!product.TryGetProperty(field, out var value) || value.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(value.GetString())) return $"{field} must be a nonempty string";
        return product.TryGetProperty("price", out var price) && price.ValueKind == JsonValueKind.Number
            && price.TryGetDecimal(out var amount) && amount >= 0 ? null : "price must be a JSON number";
    }
}
