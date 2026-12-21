using RabbitMQ.Client;
using Shop.Messaging;
using StackExchange.Redis;

namespace Shop.Basket;

internal sealed class BasketPaidWorker(IConnectionMultiplexer cache, IConfiguration configuration, ILogger<BasketPaidWorker> log)
    : MessageWorker(configuration, log, Broker.BasketQueue)
{
    protected override async Task Handle(IChannel channel, ShopEvent message, CancellationToken ct)
    {
        var paid = message.Read<PaidOrder>();
        // Clearing the contents creates a new revision, even when the basket is empty.
        const string clear = """
            if redis.call('HGET', KEYS[1], 'version') ~= ARGV[1] then
              return 0
            end
            redis.call('HSET', KEYS[1], 'version', ARGV[2], 'lines', '[]')
            return 1
            """;
        await cache.GetDatabase().ScriptEvaluateAsync(clear, [$"basket:{paid.Owner}"],
            [paid.BasketVersion, Guid.NewGuid().ToString("N")]);
    }
}
