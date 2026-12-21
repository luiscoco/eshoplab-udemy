using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace Shop.Messaging;

public sealed record ShopEvent(Guid EventId, Guid OrderId, string Topic, string? TraceParent, JsonElement? Data = null)
{
    public T Read<T>() where T : class => Data?.Deserialize<T>(Broker.Json) ?? throw new JsonException($"Missing {Topic} payload.");

    public ShopEvent Reply<T>(string topic, T data)
    {
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes($"{EventId:N}:{topic}"));
        return new ShopEvent(new Guid(digest.AsSpan(0, 16)), OrderId, topic, TraceParent,
            JsonSerializer.SerializeToElement(data, Broker.Json));
    }
}

public sealed record StockLine(Guid ProductId, int Quantity);
public sealed record StockRequest(StockLine[] Lines);
public sealed record StockResult(bool Reserved);
public sealed record StockCompletion(StockLine[] Lines, bool Commit);
public sealed record PaymentRequest(bool Decline);
public sealed record PaymentResult(bool Approved);
public sealed record PaidOrder(string Owner, string BasketVersion);
public sealed record ShippedOrder(string Owner);
public sealed record SupportAnalysisRequest(Guid CaseId);

public static class Broker
{
    public const string Exchange = "shop.events";
    public const string CheckoutTopic = "orders.submitted.v1";
    public const string StockRequestTopic = "inventory.requested.v1";
    public const string StockResultTopic = "inventory.result.v1";
    public const string StockCompletionTopic = "inventory.completed.v1";
    public const string PaymentRequestTopic = "payments.requested.v1";
    public const string PaymentResultTopic = "payments.result.v1";
    public const string PaidTopic = "orders.paid.v1";
    public const string ShippedTopic = "orders.shipped.v1";
    public const string SupportAnalysisTopic = "support.analysis-requested.v1";
    public const string OrdersQueue = "orders.workflow.v2";
    public const string InventoryQueue = "catalog.inventory.v2";
    public const string PaymentQueue = "payments.authorization.v2";
    public const string BasketQueue = "basket.paid.v2";
    public const string WebhooksQueue = "webhooks.notifications.v2";
    public const string SupportAnalysisQueue = "orders.support-analysis.v1";
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, string[]> Bindings = new()
    {
        [OrdersQueue] = [CheckoutTopic, StockResultTopic, PaymentResultTopic],
        [InventoryQueue] = [StockRequestTopic, StockCompletionTopic],
        [PaymentQueue] = [PaymentRequestTopic],
        [BasketQueue] = [PaidTopic],
        [WebhooksQueue] = [PaidTopic, ShippedTopic],
        [SupportAnalysisQueue] = [SupportAnalysisTopic],
    };

    public static ConnectionFactory Factory(IConfiguration configuration) => new()
    {
        Uri = new(configuration.GetConnectionString("event-broker")!),
        AutomaticRecoveryEnabled = false
    };

    public static async Task DeclareTopology(IChannel channel, CancellationToken ct)
    {
        const string dead = "shop.dead";
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(dead, ExchangeType.Topic, durable: true, cancellationToken: ct);
        foreach (var (queue, topics) in Bindings)
        {
            await channel.QueueDeclareAsync(queue + ".dead", durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
            await channel.QueueBindAsync(queue + ".dead", dead, queue, cancellationToken: ct);
            await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-queue-type"] = "quorum", ["x-delivery-limit"] = 4,
                    ["x-dead-letter-exchange"] = dead, ["x-dead-letter-routing-key"] = queue
                }, cancellationToken: ct);
            foreach (var topic in topics)
                await channel.QueueBindAsync(queue, Exchange, topic, cancellationToken: ct);
        }
    }

    public static async ValueTask Publish(IChannel channel, ShopEvent message, CancellationToken ct)
    {
        var properties = new BasicProperties
        {
            Persistent = true, ContentType = "application/json", MessageId = message.EventId.ToString(),
            CorrelationId = message.OrderId.ToString()
        };
        await channel.BasicPublishAsync(Exchange, message.Topic, mandatory: true, properties,
            JsonSerializer.SerializeToUtf8Bytes(message, Json), ct);
    }
}
