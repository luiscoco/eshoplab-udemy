using System.Buffers.Binary;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Shop.Storefront;

internal sealed class ShoppingRollout(IConfiguration configuration)
{
    internal string? BlockReason(ClaimsPrincipal shopper)
    {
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

    internal const string UnavailableMessage = "Shopping Assistant is outside your current preview.";
}

internal sealed class ShoppingRolloutBlockedException()
    : Exception(ShoppingRollout.UnavailableMessage);
