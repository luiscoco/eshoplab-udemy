using Xunit;

public sealed class ShopRulesTests
{
    [Fact]
    public void Shipping_uses_the_canonical_country_and_trims_whitespace()
    {
        var result = new ShippingAddress(" Demo Shopper ", " 1 Demo Lane ", " Madrid ", " 28001 ", " es ").Normalize();
        Assert.Equal(new ShippingAddress("Demo Shopper", "1 Demo Lane", "Madrid", "28001", "ES"), result);
    }

    [Theory]
    [InlineData("", "ES")]
    [InlineData("1 Demo Lane", "ZZ")]
    public void Invalid_shipping_is_rejected(string street, string country)
    {
        Assert.Null(new ShippingAddress("Demo Shopper", street, "Madrid", "28001", country).Normalize());
    }

    [Fact]
    public void Order_total_uses_the_captured_minor_unit_prices()
    {
        var lines = new[] { new OrderLine(Guid.NewGuid(), "Canyon Mug", 2, 1490, "EUR"),
                            new OrderLine(Guid.NewGuid(), "Trail Flask", 1, 2750, "EUR") };
        Assert.Equal(5730L, new OrderView(Guid.NewGuid(), "Paid", null, lines).TotalMinor);
    }
}
