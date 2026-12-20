internal static class SagaReconciliation
{
    public static async Task Run()
    {
        await using var database = await WorkshopDatabase.Create();
        await using var connection = await database.OpenAsync();
        await Lab.Execute(connection, """
            CREATE TABLE checkouts(id text PRIMARY KEY, state text NOT NULL, updated_at timestamptz NOT NULL);
            CREATE TABLE review_cases(order_id text REFERENCES checkouts(id), reason text, PRIMARY KEY(order_id, reason));
            INSERT INTO checkouts VALUES ('order-overdue','PendingPayment',@old),
                ('order-recent','PendingPayment',@recent), ('order-paid','Paid',@old);
            """, ("old", Lab.Now.AddMinutes(-20)), ("recent", Lab.Now.AddMinutes(-1)));
        var cutoff = Lab.Now.AddMinutes(-5);
        var first = await Sweep(connection, cutoff);
        var next = await Sweep(connection, cutoff);
        var reviewed = await Lab.Scalar<string>(connection, "SELECT order_id FROM review_cases");
        var state = await Lab.Scalar<string>(connection, "SELECT state FROM checkouts WHERE id=@id", ("id", reviewed));
        Lab.Check(first == 1 && next == 0 && reviewed == "order-overdue" && state == "PendingPayment",
            "Review must be unique, targeted and leave the payment state unchanged.");
        Console.WriteLine($"First sweep: {first} case | second sweep: {next} cases");
        Console.WriteLine($"Review: {reviewed} | state: {state} | reason: outcome unknown");
        Console.WriteLine("Recent and completed orders: no case");
    }

    public static Task<int> Sweep(NpgsqlConnection connection, DateTimeOffset cutoff) => Lab.Execute(connection, """
        INSERT INTO review_cases (order_id, reason)
        SELECT id, 'outcome-unknown' FROM checkouts WHERE state='PendingPayment' AND updated_at < @cutoff
        ON CONFLICT (order_id,reason) DO NOTHING;
        """, ("cutoff", cutoff));
}
