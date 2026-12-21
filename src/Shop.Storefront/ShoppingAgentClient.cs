using System.Diagnostics;
using System.Net;
using System.Security.Claims;
using Shop.Agent.Contracts;

namespace Shop.Storefront;

internal sealed class ShoppingAgentClient : IDisposable
{
    private readonly HttpClient? _client;
    private readonly ShoppingRollout _rollout;
    private readonly ShoppingRolloutSignals _signals;

    public ShoppingAgentClient(IConfiguration configuration, ShoppingRollout rollout, ShoppingRolloutSignals signals)
    {
        _rollout = rollout;
        _signals = signals;
        if (Uri.TryCreate(configuration["ShoppingAgentUrl"], UriKind.Absolute, out var address)
            && address.Scheme is "http" or "https")
        {
            // Avoid replaying an entire billable recommendation after a transient network failure.
            _client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
            {
                BaseAddress = address,
                Timeout = TimeSpan.FromSeconds(55),
                MaxResponseContentBufferSize = 1024 * 1024,
            };
        }
    }

    public bool Enabled => _client is not null;

    public Task<ShoppingReply> Recommend(ShoppingRequest request, ClaimsPrincipal shopper, CancellationToken ct) =>
        RunShopping<ShoppingReply>("recommend", "/api/v1/recommendations", request, shopper, ct);

    public Task<OrderHelpReply> Explain(OrderHelpRequest request, CancellationToken ct) =>
        Run<OrderHelpReply>("/api/v1/order-help", request, ct);

    public Task<FulfillmentReply> Prioritize(FulfillmentRequest request, CancellationToken ct) =>
        Run<FulfillmentReply>("/api/v1/fulfillment-triage", request, ct);

    public Task<ComparisonReply> Compare(ComparisonRequest request, CancellationToken ct) =>
        Run<ComparisonReply>("/api/v1/compare-products", request, ct);

    public Task<DeliveryHelpReply> ExplainDelivery(DeliveryHelpRequest request, CancellationToken ct) =>
        Run<DeliveryHelpReply>("/api/v1/delivery-help", request, ct);

    public Task<ShoppingGoalChangeReply> ProposeGoalChange(ShoppingGoalChangeRequest request, ClaimsPrincipal shopper, CancellationToken ct) =>
        RunShopping<ShoppingGoalChangeReply>("change_goal", "/api/v1/shopping-goal/change", request, shopper, ct);

    private async Task<TReply> RunShopping<TReply>(string operation, string path, object request,
        ClaimsPrincipal shopper, CancellationToken ct) where TReply : class
    {
        var reason = _rollout.BlockReason(shopper);
        _signals.Decided(operation, reason ?? "forwarded");
        if (reason is not null) throw new ShoppingRolloutBlockedException(reason);

        var clock = Stopwatch.StartNew();
        var outcome = "failed";
        try
        {
            var reply = await Run<TReply>(path, request, ct);
            outcome = "completed";
            return reply;
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.GatewayTimeout)
        {
            outcome = ex.StatusCode == HttpStatusCode.TooManyRequests ? "rate_limited" : "timeout";
            throw;
        }
        catch (OperationCanceledException)
        {
            outcome = ct.IsCancellationRequested ? "cancelled" : "timeout";
            throw;
        }
        finally
        {
            _signals.Finished(operation, outcome, clock.ElapsedMilliseconds);
        }
    }

    private async Task<TReply> Run<TReply>(string path, object request, CancellationToken ct) where TReply : class
    {
        if (_client is null) throw new InvalidOperationException("The shopping assistant is disabled.");
        using var response = await _client.PostAsJsonAsync(path, request, ct);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            throw new HttpRequestException("The recommendation limit was reached.", null, response.StatusCode);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TReply>(ct) ?? throw new HttpRequestException("The agent returned no result.");
    }

    public void Dispose() => _client?.Dispose();
}
