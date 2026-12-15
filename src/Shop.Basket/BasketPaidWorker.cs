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
        const string clear = "if redis.call('HGET', KEYS[1], 'version') == ARGV[1] then return redis.call('DEL',KEYS[1]) end return 0";
        await cache.GetDatabase().ScriptEvaluateAsync(clear, [$"basket:{paid.Owner}"], [paid.BasketVersion]);
    }
}
