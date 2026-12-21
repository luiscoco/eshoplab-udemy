using System.Buffers.Binary;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Shop.Storefront;

internal sealed class ShoppingRollout(IConfiguration configuration)
{
    internal string? BlockReason(ClaimsPrincipal shopper)
    {
        if (configuration["ShoppingRollout:ControlFile"] is { } path && !AllowsNewRuns(path))
            return "paused";

        var setting = configuration["ShoppingRollout:Percent"];
        var percent = 100;
        if (setting is not null && (!int.TryParse(setting, out percent) || percent is < 0 or > 100))
            return "outside_cohort";
        if (percent == 100) return null;
        if (percent == 0 || AssistantBasketTickets.Shopper(shopper) is not { } subject) return "outside_cohort";

        // Stable across sessions, process restarts, and storefront replicas.
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes("shopping-assistant:v1:" + subject));
        var bucket = BinaryPrimitives.ReadUInt32BigEndian(digest) % 100;
        return bucket < percent ? null : "outside_cohort";
    }

    private static bool AllowsNewRuns(string path)
    {
        if (!Path.IsPathFullyQualified(path)) return false;
        try
        {
            return string.Equals(File.ReadAllText(path).Trim(), "running", StringComparison.Ordinal);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }
}

internal sealed class ShoppingRolloutBlockedException(string reason) : Exception(
    reason == "paused" ? "Shopping Assistant is paused. You can still shop in the catalog."
                       : "Shopping Assistant is outside your current preview.");
