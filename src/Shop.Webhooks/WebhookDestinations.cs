namespace Shop.Webhooks;

internal sealed class WebhookDestinations(IConfiguration configuration)
{
    private readonly Dictionary<string, Uri> origins = ReadOrigins(configuration);
    public IEnumerable<string> Keys => origins.Keys;
    public Uri? Find(string key) => origins.GetValueOrDefault(key);

    public static bool Supports(string? eventType) => eventType is "order.paid" or "order.shipped";

    private static Dictionary<string, Uri> ReadOrigins(IConfiguration config)
    {
        var result = new Dictionary<string, Uri>(StringComparer.Ordinal);
        Add("local", config["Webhook:Receiver"]);
        Add("secondary", config["Webhook:Secondary"]);
        return result;

        void Add(string key, string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")
                || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0 || uri.UserInfo.Length != 0)
                throw new InvalidOperationException($"Webhook destination {key} must be an HTTP origin.");
            result.Add(key, uri);
        }
    }
}
