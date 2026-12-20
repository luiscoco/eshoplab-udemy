internal static class EventEvolution
{
    public static async Task Run()
    {
        await using var broker = await Lab.Broker();
        await using var channel = await broker.CreateChannelAsync();
        var exchange = $"orders-{Guid.NewGuid():N}";
        await channel.ExchangeDeclareAsync(exchange, "topic", durable: false, autoDelete: true);
        var oldQueue = (await channel.QueueDeclareAsync(queue: "", durable: false, exclusive: true, autoDelete: true)).QueueName;
        var newQueue = (await channel.QueueDeclareAsync(queue: "", durable: false, exclusive: true, autoDelete: true)).QueueName;
        await channel.QueueBindAsync(oldQueue, exchange, "order.paid");
        await channel.QueueBindAsync(newQueue, exchange, "order.paid");
        await channel.BasicPublishAsync(exchange, "order.paid", Lab.Json(new PaymentV1("paid-old", 14.90m)));
        await channel.BasicPublishAsync(exchange, "order.paid", Lab.Json(new PaymentV2("paid-new", 19.90m, "EUR")));

        var oldFirst = await Consume<PaymentV1>(channel, oldQueue);
        var oldSecond = await Consume<PaymentV1>(channel, oldQueue);
        var newFirst = await Consume<PaymentV2>(channel, newQueue);
        var newSecond = await Consume<PaymentV2>(channel, newQueue);
        Lab.Check(oldFirst is { OrderId: "paid-old", Amount: 14.90m } && oldSecond is { OrderId: "paid-new", Amount: 19.90m },
            "The original consumer must keep reading both forms.");
        Lab.Check(newFirst is { OrderId: "paid-old", Amount: 14.90m, Currency: null }
            && newSecond is { OrderId: "paid-new", Amount: 19.90m, Currency: "EUR" },
            "The revised consumer must handle absence and the new value.");
        Console.WriteLine("RabbitMQ order.paid: 2 messages delivered to each version");
        Console.WriteLine("V1 reader: original identifiers and numeric amounts agree");
        Console.WriteLine($"V2 reader: old currency = {newFirst.Currency ?? "absent"}; new currency = {newSecond.Currency}");
    }

    private static async Task<T> Consume<T>(IChannel channel, string queue)
    {
        var item = await channel.BasicGetAsync(queue, autoAck: false)
            ?? throw new InvalidOperationException("Expected a routed order.paid event.");
        var result = Lab.Read<T>(item.Body.Span);
        await channel.BasicAckAsync(item.DeliveryTag, multiple: false);
        return result;
    }

    private sealed record PaymentV1(string OrderId, decimal Amount);
    private sealed record PaymentV2(string OrderId, decimal Amount, string? Currency);
}
