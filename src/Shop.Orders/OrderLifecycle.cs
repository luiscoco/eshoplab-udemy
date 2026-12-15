internal enum OrderStatus
{
    Submitted,
    AwaitingValidation,
    StockConfirmed,
    Paid,
    Shipped,
    Cancelled
}

internal static class OrderLifecycle
{
    public static bool CanMove(OrderStatus current, OrderStatus next) => (current, next) switch
    {
        (OrderStatus.Submitted, OrderStatus.AwaitingValidation or OrderStatus.Cancelled) => true,
        (OrderStatus.AwaitingValidation, OrderStatus.StockConfirmed or OrderStatus.Cancelled) => true,
        (OrderStatus.StockConfirmed, OrderStatus.Paid or OrderStatus.Cancelled) => true,
        (OrderStatus.Paid, OrderStatus.Shipped) => true,
        _ => false
    };

    public static bool CanChangeByRequest(OrderStatus current, OrderStatus next) => (current, next) is
        (OrderStatus.Submitted, OrderStatus.Cancelled) or (OrderStatus.Paid, OrderStatus.Shipped);
}

internal sealed record OrderTransition(string Status, string? Reason, DateTime AtUtc);
internal enum TransitionResult { Changed, NotFound, Invalid }
