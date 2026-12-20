using System.Diagnostics;

internal static class ProductionReadiness
{
    public static async Task Run()
    {
        using var incident = new Activity("eshop.workshop.incident").SetIdFormat(ActivityIdFormat.W3C).Start();
        await using var catalog = await GatewayWorkshop.Start(canary: true);
        catalog.Exposure = 10;
        catalog.CandidateUnavailable = true;
        var outage = await CatalogCanary.Sample(catalog.Client);
        Lab.Check(outage.CandidateErrors > 0 && outage.LegacyErrors == 0, "The incident must identify the failing candidate.");
        catalog.Exposure = 0;
        var rollback = await CatalogCanary.Sample(catalog.Client);
        Lab.Check(rollback.Legacy == 100 && rollback.Candidate == 0 && rollback.LegacyErrors == 0, "Rollback did not restore the shop.");

        await using var broker = await Lab.Broker();
        await using var channel = await broker.CreateChannelAsync();
        var queue = (await channel.QueueDeclareAsync(queue: "", durable: false, exclusive: true, autoDelete: true)).QueueName;
        var payload = Lab.Json(new { orderId = "retry-demo", trace = incident.TraceId.ToString() });
        await channel.BasicPublishAsync("", queue, payload);
        var first = await channel.BasicGetAsync(queue, autoAck: false)
            ?? throw new InvalidOperationException("The exercise did not receive its first delivery.");
        Lab.Check(!first.Redelivered, "Expected the first attempt.");
        await channel.BasicNackAsync(first.DeliveryTag, multiple: false, requeue: true);
        var retry = await channel.BasicGetAsync(queue, autoAck: false)
            ?? throw new InvalidOperationException("The exercise did not receive the controlled retry.");
        Lab.Check(retry.Redelivered && retry.Body.Span.SequenceEqual(payload), "The retry changed delivery identity.");
        await channel.BasicAckAsync(retry.DeliveryTag, multiple: false);

        await using var database = await WorkshopDatabase.Create();
        await using var connection = await database.OpenAsync();
        await Lab.Execute(connection, """
            CREATE TABLE checkouts(id text PRIMARY KEY, state text NOT NULL, updated_at timestamptz NOT NULL);
            CREATE TABLE refund_intents(payment_id text PRIMARY KEY, order_id text NOT NULL REFERENCES checkouts(id));
            CREATE TABLE review_cases(order_id text REFERENCES checkouts(id), reason text, PRIMARY KEY(order_id,reason));
            INSERT INTO checkouts VALUES ('cancelled-demo','Cancelled',@old), ('unknown-demo','PendingPayment',@old);
            """, ("old", Lab.Now.AddMinutes(-20)));
        var refund = await SagaCompensation.RefundLatePayment(connection, "cancelled-demo", "late-payment-demo");
        var duplicate = await SagaCompensation.RefundLatePayment(connection, "cancelled-demo", "late-payment-demo");
        var review = await SagaReconciliation.Sweep(connection, Lab.Now.AddMinutes(-5));
        Lab.Check(refund == 1 && duplicate == 0 && review == 1, "Refund and escalation decisions must be independently verified.");
        var reviewOrder = await Lab.Scalar<string>(connection, "SELECT order_id FROM review_cases");
        Lab.Check(reviewOrder == "unknown-demo", "A confirmed late payment should not create an unknown-payment case.");
        Console.WriteLine($"Incident trace: {incident.TraceId}");
        Console.WriteLine($"Rollback: {outage.CandidateErrors} candidate errors > all 100 requests served by legacy");
        Console.WriteLine("Retry: one requeued RabbitMQ delivery, then acknowledged");
        Console.WriteLine($"Compensate: {refund} confirmed late-payment refund intent; duplicate {duplicate}");
        Console.WriteLine($"Escalate: {review} case for {reviewOrder}, payment outcome unknown");
    }
}
