using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Shop.Mobile;

internal sealed class ShopSession
{
    private readonly HttpClient gateway = new()
    {
        BaseAddress = new Uri(Environment.GetEnvironmentVariable("EshopMobileGateway") ?? "http://localhost:5186")
    };
    private readonly HttpClient identity = new()
    {
        BaseAddress = new Uri(Environment.GetEnvironmentVariable("EshopMobileIdentity") ??
            "http://localhost:5184/realms/shop/")
    };
    private string? token;

    public bool SignedIn => token is not null;
    public void SignOut() => token = null;
    public async Task<T> Catalog<T>(string route) => await gateway.GetFromJsonAsync<T>(route)
        ?? throw new InvalidOperationException("The catalog returned an empty response.");

    public async Task<byte[]> Picture(string path)
    {
        if (!path.StartsWith("/api/v1/", StringComparison.Ordinal))
            throw new InvalidOperationException("The product image is unavailable.");
        return await gateway.GetByteArrayAsync(path);
    }

    public async Task SignIn(Func<string, Uri, Task> display, CancellationToken ct)
    {
        using var start = await identity.PostAsync("protocol/openid-connect/auth/device",
            Form(("client_id", "mobile"), ("scope", "openid basket orders")), ct);
        start.EnsureSuccessStatusCode();
        var device = await start.Content.ReadFromJsonAsync<DeviceCode>(cancellationToken: ct)
            ?? throw new InvalidOperationException("The identity service did not return a sign-in code.");
        if (!Uri.TryCreate(device.VerificationUri, UriKind.Absolute, out var verification) ||
            verification.GetLeftPart(UriPartial.Authority) != identity.BaseAddress!.GetLeftPart(UriPartial.Authority))
            throw new InvalidOperationException("The sign-in address does not match the identity service.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(device.ExpiresIn));
        await display(device.UserCode, verification);
        var interval = Math.Max(1, device.Interval);
        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(interval), deadline.Token);
            using var response = await identity.PostAsync("protocol/openid-connect/token",
                Form(("client_id", "mobile"), ("device_code", device.Code),
                    ("grant_type", "urn:ietf:params:oauth:grant-type:device_code")), deadline.Token);
            var result = await response.Content.ReadFromJsonAsync<TokenResult>(cancellationToken: deadline.Token);
            if (response.IsSuccessStatusCode && result?.AccessToken is { Length: > 0 } access)
            {
                token = access;
                return;
            }
            if (result?.Error == "authorization_pending") continue;
            if (result?.Error == "slow_down")
            {
                interval += 5;
                continue;
            }
            throw new InvalidOperationException("Sign-in was declined or expired. Request a new code.");
        }
    }

    public async Task<T> Send<T>(HttpMethod method, string route, object? body = null, Guid? idempotencyKey = null)
    {
        var access = token ?? throw new InvalidOperationException("Sign in to continue.");
        using var request = new HttpRequestMessage(method, $"/mobile/v1/{route}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (idempotencyKey is { } key) request.Headers.Add("Idempotency-Key", key.ToString());
        using var response = await gateway.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            SignOut();
            throw new InvalidOperationException("Your session expired. Sign in again.");
        }
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            var details = await response.Content.ReadFromJsonAsync<ConflictResult>();
            throw new InvalidOperationException(details?.Message ?? "The basket changed. Review it again.");
        }
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>()
            ?? throw new InvalidOperationException("The shop returned an empty response.");
    }

    private static FormUrlEncodedContent Form(params (string Name, string Value)[] values) =>
        new(values.Select(value => new KeyValuePair<string, string>(value.Name, value.Value)));

    private sealed record DeviceCode(
        [property: JsonPropertyName("device_code")] string Code,
        [property: JsonPropertyName("user_code")] string UserCode,
        [property: JsonPropertyName("verification_uri")] string VerificationUri,
        [property: JsonPropertyName("expires_in")] int ExpiresIn,
        [property: JsonPropertyName("interval")] int Interval);
    private sealed record TokenResult(
        [property: JsonPropertyName("access_token")] string? AccessToken, string? Error);
    private sealed record ConflictResult(string? Message);
}
