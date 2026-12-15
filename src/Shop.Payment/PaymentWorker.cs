using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Shop.Messaging;

namespace Shop.Payment;

internal sealed class PaymentWorker(IConfiguration configuration, ILogger<PaymentWorker> log)
    : MessageWorker(configuration, log, Broker.PaymentQueue)
{
    protected override async Task Handle(IChannel channel, ShopEvent message, CancellationToken ct)
    {
        var payment = message.Read<PaymentRequest>();
        await Broker.Publish(channel, message.Reply(Broker.PaymentResultTopic, new PaymentResult(!payment.Decline)), ct);
    }
}
