internal static class SagaCompensation
{
    public static async Task Run()
    {
        await using var database = await WorkshopDatabase.Create();
        await using var connection = await database.OpenAsync();
        await Lab.Execute(connection, """
            CREATE TABLE checkouts(id text PRIMARY KEY, state text NOT NULL);
            CREATE TABLE refund_intents(payment_id text PRIMARY KEY, order_id text NOT NULL REFERENCES checkouts(id));
            INSERT INTO checkouts VALUES ('order-cancelled', 'Cancelled');
            """);

        var first = await RefundLatePayment(connection, "order-cancelled", "payment-101");
        var replay = await RefundLatePayment(connection, "order-cancelled", "payment-101");
        var count = await Lab.Scalar<long>(connection, "SELECT count(*) FROM refund_intents");
        var state = await Lab.Scalar<string>(connection, "SELECT state FROM checkouts WHERE id='order-cancelled'");
        Lab.Check(first == 1 && replay == 0 && count == 1 && state == "Cancelled", "Incorrect compensation outcome.");
        Console.WriteLine($"Payment payment-101: first delivery inserts {first}; replay inserts {replay}.");
        Console.WriteLine($"Persisted refund intents: {count} | checkout: {state}");
    }

    public static Task<int> RefundLatePayment(NpgsqlConnection connection, string orderId, string paymentId) =>
        Lab.Execute(connection, """
            INSERT INTO refund_intents(payment_id, order_id)
            SELECT @payment, id FROM checkouts WHERE id=@order AND state='Cancelled'
            ON CONFLICT (payment_id) DO NOTHING;
            """, ("payment", paymentId), ("order", orderId));
}
