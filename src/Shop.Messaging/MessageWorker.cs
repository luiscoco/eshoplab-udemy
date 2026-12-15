using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace Shop.Messaging;

public abstract class MessageWorker(IConfiguration configuration, ILogger log, string queue) : BackgroundService
{
    public const string Instrumentation = "eShopLab.Messaging";
    private static readonly ActivitySource Traces = new(Instrumentation);
    protected IConfiguration Configuration { get; } = configuration;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await Broker.Factory(Configuration).CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), stoppingToken);
                await Broker.DeclareTopology(channel, stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    var delivery = await channel.BasicGetAsync(queue, autoAck: false, stoppingToken);
                    if (delivery is null)
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(300), stoppingToken);
                        continue;
                    }
                    try
                    {
                        var message = JsonSerializer.Deserialize<ShopEvent>(delivery.Body.Span, Broker.Json)
                            ?? throw new JsonException("Missing event envelope.");
                        _ = ActivityContext.TryParse(message.TraceParent, null, out var parent);
                        using var activity = Traces.StartActivity(message.Topic, ActivityKind.Consumer, parent);
                        activity?.SetTag("order.id", message.OrderId);
                        await Handle(channel, message, stoppingToken);
                        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
                        log.LogInformation("Handled {Topic} for order {OrderId}.", message.Topic, message.OrderId);
                    }
                    catch (Exception error) when (error is JsonException or InvalidDataException)
                    {
                        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                    }
                    catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                    {
                        log.LogWarning("Queue {Queue} will retry after {ErrorType}.", queue, error.GetType().Name);
                        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, stoppingToken);
                        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    }
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Queue {Queue} will reconnect after {ErrorType}.", queue, error.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    protected abstract Task Handle(IChannel channel, ShopEvent message, CancellationToken ct);
}
