using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Shop.Agent.Contracts;

namespace Shop.Storefront;

internal static class ShopWebhookDelivery
{
    private const string Route = "/webhooks/{subscriptionId:guid}/deliveries/{eventId:guid}";

    internal static void Map(WebApplication app)
    {
        app.MapGet(Route, async (Guid subscriptionId, Guid eventId, HttpContext http, IHttpClientFactory clients,
            IAntiforgery anti, ShoppingAgentClient agent, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            var detail = await Read(subscriptionId, eventId, http, clients, ct);
            return detail is null ? Results.NotFound() : Page(detail, subscriptionId, http, anti, agent.Enabled);
        }).RequireAuthorization();
        app.MapPost(Route, Explain).RequireAuthorization();
    }

    private static async Task<IResult> Explain(Guid subscriptionId, Guid eventId, HttpContext http,
        IHttpClientFactory clients, IAntiforgery anti, ShoppingAgentClient agent, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        await anti.ValidateRequestAsync(http);
        var detail = await Read(subscriptionId, eventId, http, clients, ct);
        if (detail is null) return Results.NotFound();
        if (!agent.Enabled) return Page(detail, subscriptionId, http, anti, false);

        var snapshot = detail.Snapshot();
        DeliveryHelpReply? reply;
        try { reply = await agent.ExplainDelivery(snapshot, ct); }
        catch (Exception error) when (error is JsonException or HttpRequestException ||
            error is OperationCanceledException && !ct.IsCancellationRequested)
        {
            reply = null;
        }

        DeliveryDetail? current;
        try { current = await Read(subscriptionId, eventId, http, clients, ct); }
        catch (Exception error) when (error is JsonException or HttpRequestException)
        {
            return Results.Problem("Delivery facts could not be refreshed.", statusCode: 503);
        }
        if (current is null) return Results.NotFound();
        if (current.State != detail.State || current.Attempts != detail.Attempts || current.HttpStatus != detail.HttpStatus)
            return Page(current, subscriptionId, http, anti, true, notice: "Delivery facts changed. Review the current attempt.");

        return reply is { Provider: "OpenAI Agents SDK", ToolCalls: 1, ModelTurns: >= 2 and <= 3 }
            && reply.Guidance == snapshot.ExpectedGuidance()
            ? Page(current, subscriptionId, http, anti, true, reply)
            : Page(current, subscriptionId, http, anti, true, notice: "Hosted guidance is unavailable. Use the recorded delivery facts.");
    }

    private static async Task<DeliveryDetail?> Read(Guid subscriptionId, Guid eventId, HttpContext http,
        IHttpClientFactory clients, CancellationToken ct)
    {
        using var api = await ShopWebhooks.Authorized(http, clients);
        using var response = await api.GetAsync($"/api/webhooks/{subscriptionId:D}/deliveries/{eventId:D}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DeliveryDetail>(ct);
    }

    private static IResult Page(DeliveryDetail detail, Guid subscriptionId, HttpContext http, IAntiforgery anti,
        bool canAsk, DeliveryHelpReply? reply = null, string? notice = null)
    {
        var response = detail.HttpStatus is int status ? $"HTTP {status}" : "No HTTP response recorded";
        var message = notice is null ? "" : $"<p role=\"status\">{ShopBasket.Encode(notice)}</p>";
        var form = canAsk ? $"""
            <form method="post" action="/webhooks/{subscriptionId:D}/deliveries/{detail.EventId:D}">
                {ShopBasket.HiddenToken(http, anti)}
                <button class="shop-action" type="submit">Explain this delivery</button>
            </form>
            """ : "";
        var explanation = reply is null ? "" : $"""
            <section aria-label="Delivery explanation">
                <h2>Delivery explanation</h2>
                <p data-testid="webhook-guidance">{GuidanceText(reply.Guidance)}</p>
                <p data-testid="webhook-provider">OpenAI Agents SDK · {ShopBasket.Encode(reply.Model)}</p>
                <p data-testid="webhook-trace">read_delivery_snapshot · {reply.ToolCalls} tool call · {reply.ModelTurns} model turns</p>
            </section>
            """;
        var receivers = detail.Related.Length == 0 ? "" : $"""
            <section aria-labelledby="other-receiver-outcomes">
                <h2 id="other-receiver-outcomes">Other receivers for this event</h2>
                <ul>{string.Concat(detail.Related.Select(receiver => ReceiverLine(detail.EventId, receiver)))}</ul>
            </section>
            """;

        return ShopIdentity.Page("Webhook delivery", $"""
            <h1>Webhook delivery</h1>
            <p><a href="/webhooks">Back to delivery history</a></p>
            <h2>{ShopWebhooks.Name(detail.DestinationKey)}</h2>
            <dl>
                <dt>Event</dt><dd>{ShopBasket.Encode(detail.EventType)}</dd>
                <dt>State</dt><dd data-testid="webhook-state">{ShopBasket.Encode(detail.State)}</dd>
                <dt>Attempts</dt><dd data-testid="webhook-attempts">{detail.Attempts}</dd>
                <dt>Receiver response</dt><dd data-testid="webhook-response">{response}</dd>
            </dl>
            {receivers}
            {message}
            {explanation}
            {form}
            <p><a href="/orders/{detail.OrderId:D}">View linked order</a></p>
            """, wide: true);
    }

    private static string ReceiverLine(Guid eventId, ReceiverOutcome receiver)
    {
        var response = receiver.HttpStatus is int status ? $"HTTP {status}" : "No HTTP response recorded";
        return $"""
            <li data-testid="webhook-related">
                <a href="/webhooks/{receiver.SubscriptionId:D}/deliveries/{eventId:D}">{ShopWebhooks.Name(receiver.DestinationKey)}</a>
                · {ShopBasket.Encode(receiver.State)} · Attempts {receiver.Attempts} · {response}
            </li>
            """;
    }

    private static string GuidanceText(string code) => code switch
    {
        "delivery_confirmed" => "The receiver accepted this event.",
        "await_result" => "The worker is recording the current attempt.",
        "wait_for_retry" => "The worker recorded a retryable result and will attempt this receiver again.",
        "retry_limit_reached" => "The worker reached the retry limit for this receiver. Review the receiver before a later event.",
        _ => "The delivery failed. Review the receiver settings and its recorded response."
    };

    private sealed record DeliveryDetail(Guid EventId, Guid OrderId, string DestinationKey, string EventType,
        int Attempts, string State, int? HttpStatus, ReceiverOutcome[] Related)
    {
        internal DeliveryHelpRequest Snapshot() => new(State, Attempts, HttpStatus switch
        {
            null => "no_response",
            >= 200 and < 300 => "success",
            429 => "rate_limited",
            >= 500 => "server_error",
            _ => "other"
        });
    }

    private sealed record ReceiverOutcome(Guid SubscriptionId, string DestinationKey, int Attempts, string State, int? HttpStatus);
}
