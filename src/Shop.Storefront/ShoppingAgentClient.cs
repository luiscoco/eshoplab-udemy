using System.Net;
using Shop.Agent.Contracts;

namespace Shop.Storefront;

internal sealed class ShoppingAgentClient : IDisposable
{
    private readonly HttpClient? _client;

    public ShoppingAgentClient(IConfiguration configuration)
    {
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

    public async Task<ShoppingReply> Recommend(ShoppingRequest request, CancellationToken ct)
    {
        if (_client is null) throw new InvalidOperationException("The shopping assistant is disabled.");
        using var response = await _client.PostAsJsonAsync("/api/v1/recommendations", request, ct);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            throw new HttpRequestException("The recommendation limit was reached.", null, response.StatusCode);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ShoppingReply>(ct) ?? throw new HttpRequestException("The agent returned no result.");
    }

    public void Dispose() => _client?.Dispose();
}
