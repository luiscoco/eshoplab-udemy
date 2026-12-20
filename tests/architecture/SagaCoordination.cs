internal static class SagaCoordination
{
    private enum Event { OrderSubmitted, StockReserved, PaymentSucceeded }
    private enum State { AwaitingStock, AwaitingPayment, Paid }

    public static Task Run()
    {
        var events = new Queue<Event>();
        events.Enqueue(Event.OrderSubmitted);
        var choreography = new List<string>();
        var order = State.AwaitingStock;
        while (events.TryDequeue(out var received))
        {
            switch (received)
            {
                case Event.OrderSubmitted:
                    choreography.Add("Catalog reserves");
                    events.Enqueue(Event.StockReserved);
                    break;
                case Event.StockReserved:
                    choreography.Add("Payment charges");
                    events.Enqueue(Event.PaymentSucceeded);
                    break;
                case Event.PaymentSucceeded:
                    order = State.Paid;
                    choreography.Add("Orders marks Paid");
                    break;
            }
        }

        var coordinator = new List<string>();
        var workflow = State.AwaitingStock;
        foreach (var reply in new[] { Event.OrderSubmitted, Event.StockReserved, Event.PaymentSucceeded })
        {
            (workflow, var action) = (workflow, reply) switch
            {
                (State.AwaitingStock, Event.OrderSubmitted) => (State.AwaitingStock, "ReserveStock"),
                (State.AwaitingStock, Event.StockReserved) => (State.AwaitingPayment, "RequestPayment"),
                (State.AwaitingPayment, Event.PaymentSucceeded) => (State.Paid, "CompleteOrder"),
                _ => throw new InvalidOperationException("Reply does not apply to the current workflow state."),
            };
            coordinator.Add(action);
        }
        Lab.Check(order == State.Paid && workflow == State.Paid, "Both flows must reach Paid.");
        Console.WriteLine("Choreography: " + string.Join(" > ", choreography));
        Console.WriteLine("Orders commands: " + string.Join(" > ", coordinator));
        Console.WriteLine($"Choreography: {order} | Coordinator: {workflow}");
        return Task.CompletedTask;
    }
}
