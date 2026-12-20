using System.Collections.Concurrent;

internal static class RabbitBacklog
{
    public static async Task Run()
    {
        await using var connection = await Lab.Broker();
        await using var publisher = await connection.CreateChannelAsync();
        await using var first = await connection.CreateChannelAsync();
        await using var second = await connection.CreateChannelAsync();
        var queue = (await publisher.QueueDeclareAsync(queue: "", durable: false, exclusive: true, autoDelete: true)).QueueName;
        var effects = new ConcurrentDictionary<string, byte>();
        var counts = new int[2];
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var deliveries = 0;
        var ids = Enumerable.Range(1, 11).Select(i => $"order-{i:D2}").Append("order-01").ToArray();

        async Task Subscribe(IChannel channel, int worker)
        {
            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 2, global: false);
            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, delivery) =>
            {
                try
                {
                    var businessId = Encoding.UTF8.GetString(delivery.Body.Span);
                    await Task.Delay(20);
                    effects.TryAdd(businessId, 0);
                    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
                    Interlocked.Increment(ref counts[worker]);
                    if (Interlocked.Increment(ref deliveries) == ids.Length) completed.TrySetResult();
                }
                catch (Exception error) { completed.TrySetException(error); }
            };
            await channel.BasicConsumeAsync(queue: queue, autoAck: false, consumer: consumer);
        }

        await Subscribe(first, 0);
        await Subscribe(second, 1);
        foreach (var id in ids) await publisher.BasicPublishAsync("", queue, Encoding.UTF8.GetBytes(id));
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(15));
        var ready = (await publisher.QueueDeclarePassiveAsync(queue)).MessageCount;
        Lab.Check(counts.All(count => count > 0) && deliveries == 12 && effects.Count == 11 && ready == 0,
            "Backlog did not drain with the expected unique effects.");
        Console.WriteLine($"Worker A: {counts[0]} deliveries | Worker B: {counts[1]} deliveries | prefetch: 2");
        Console.WriteLine($"Acknowledged: {deliveries} | unique effects: {effects.Count} | ready queue: {ready}");
    }
}
