internal static class SagaTimeout
{
    public static async Task Run()
    {
        await using var database = await WorkshopDatabase.Create();
        await using (var firstWorker = await database.OpenAsync())
        {
            await Lab.Execute(firstWorker, """
                CREATE TABLE reservations(order_id text PRIMARY KEY, expires_at timestamptz NOT NULL, state text NOT NULL);
                INSERT INTO reservations VALUES ('order-due', @due, 'Reserved'), ('order-future', @future, 'Reserved');
                """, ("due", Lab.Now.AddMinutes(-1)), ("future", Lab.Now.AddMinutes(2)));
        }

        await using var replacement = await database.OpenAsync();
        var firstPoll = await Expire(replacement, Lab.Now);
        var secondPoll = await Expire(replacement, Lab.Now);
        var future = await Lab.Scalar<string>(replacement, "SELECT state FROM reservations WHERE order_id='order-future'");
        Lab.Check(firstPoll == 1 && secondPoll == 0 && future == "Reserved", "Expiry was not durable and idempotent.");
        Console.WriteLine("Original worker connection closed; replacement opened Postgres.");
        Console.WriteLine($"Due reservations expired: first poll {firstPoll}, next poll {secondPoll}");
        Console.WriteLine($"Future reservation: {future}");
    }

    private static Task<int> Expire(NpgsqlConnection connection, DateTimeOffset now) => Lab.Execute(connection, """
        UPDATE reservations SET state='Expired' WHERE state='Reserved' AND expires_at <= @now;
        """, ("now", now));
}
