using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Shop.Agent.Contracts;

namespace Shop.Storefront;

internal sealed record BasketDraft(string Shopper, Guid[] ProductIds, int BudgetMinor);
internal sealed record ReviewedItem(Guid Id, int PriceMinor);
internal sealed record BasketApproval(string Shopper, string BasketVersion, int BudgetMinor, ReviewedItem[] Items);

internal sealed class AssistantBasketTickets(IDataProtectionProvider protection)
{
    private readonly ITimeLimitedDataProtector _draft = protection
        .CreateProtector("Shop.Storefront.AssistantBasket.Draft.v1").ToTimeLimitedDataProtector();
    private readonly ITimeLimitedDataProtector _approval = protection
        .CreateProtector("Shop.Storefront.AssistantBasket.Approval.v1").ToTimeLimitedDataProtector();

    internal static string? Shopper(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && user.FindFirst("sub")?.Value is { Length: > 0 } subject
            ? subject
            : null;

    internal string? CreateDraft(ClaimsPrincipal user, ShoppingReply reply)
    {
        var shopper = Shopper(user);
        var ids = reply.Products.Select(product => product.Id).Distinct().ToArray();
        if (shopper is null || reply.Status != "matched" || ids.Length is < 1 or > 3
            || ids.Contains(Guid.Empty) || ids.Length != reply.Products.Length || reply.BudgetMinor is < 100 or > 100_000)
            return null;

        return _draft.Protect(JsonSerializer.Serialize(new BasketDraft(shopper, ids, reply.BudgetMinor)), TimeSpan.FromMinutes(10));
    }

    internal BasketDraft? ReadDraft(ClaimsPrincipal user, string ticket)
    {
        var draft = Read<BasketDraft>(_draft, ticket);
        return draft is not null && draft.Shopper == Shopper(user) ? draft : null;
    }

    internal string CreateApproval(BasketApproval approval) =>
        _approval.Protect(JsonSerializer.Serialize(approval), TimeSpan.FromMinutes(5));

    internal BasketApproval? ReadApproval(ClaimsPrincipal user, string ticket)
    {
        var approval = Read<BasketApproval>(_approval, ticket);
        return approval is not null && approval.Shopper == Shopper(user) ? approval : null;
    }

    private static T? Read<T>(ITimeLimitedDataProtector protector, string ticket) where T : class
    {
        if (ticket.Length is 0 or > 4096) return null;
        try
        {
            return JsonSerializer.Deserialize<T>(protector.Unprotect(ticket));
        }
        catch (Exception error) when (error is CryptographicException or JsonException)
        {
            return null;
        }
    }
}
