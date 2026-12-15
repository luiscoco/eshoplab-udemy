using Xunit;

public sealed class OrderLifecycleTests
{
    [Theory]
    [InlineData("Submitted", "AwaitingValidation", true)]
    [InlineData("AwaitingValidation", "StockConfirmed", true)]
    [InlineData("StockConfirmed", "Paid", true)]
    [InlineData("Paid", "Shipped", true)]
    [InlineData("Submitted", "Paid", false)]
    [InlineData("Paid", "Cancelled", false)]
    [InlineData("Cancelled", "Paid", false)]
    public void WorkflowOnlyUsesDefinedTransitions(string from, string to, bool expected) =>
        Assert.Equal(expected, OrderLifecycle.CanMove(Enum.Parse<OrderStatus>(from), Enum.Parse<OrderStatus>(to)));

    [Fact]
    public void ShopperCanCancelBeforeValidation()
    {
        Assert.True(OrderLifecycle.CanChangeByRequest(OrderStatus.Submitted, OrderStatus.Cancelled));
        Assert.False(OrderLifecycle.CanChangeByRequest(OrderStatus.StockConfirmed, OrderStatus.Cancelled));
    }
}
