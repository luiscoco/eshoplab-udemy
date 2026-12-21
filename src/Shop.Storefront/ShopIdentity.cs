using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;

namespace Shop.Storefront;

internal static class ShopIdentity
{
    internal const string Cookie = "Shop.Session";
    private const string OpenId = "Shop.Keycloak";

    public static void AddShopIdentity(this WebApplicationBuilder builder)
    {
        var authority = new Uri(builder.Configuration["Identity:Authority"]
            ?? throw new InvalidOperationException("Start the storefront with the Aspire AppHost."));
        var development = authority.IsLoopback && builder.Environment.IsDevelopment();
        if (authority.Scheme != "https" && !development)
            throw new InvalidOperationException("The identity authority must use HTTPS outside local Development.");

        builder.Services.AddAuthentication(options =>
        {
            options.DefaultScheme = Cookie;
            options.DefaultChallengeScheme = OpenId;
        })
        .AddCookie(Cookie, options => options.Cookie.Name = "eShopLab.Session")
        .AddOpenIdConnect(OpenId, options =>
        {
            options.Authority = authority.AbsoluteUri.TrimEnd('/');
            options.ClientId = "storefront";
            options.ClientSecret = builder.Configuration["Identity:ClientSecret"];
            options.ResponseType = "code";
            options.ResponseMode = "query";
            options.UsePkce = true;
            options.SaveTokens = true;
            options.MapInboundClaims = false;
            options.TokenValidationParameters.NameClaimType = "preferred_username";
            options.RequireHttpsMetadata = !development;
            options.Scope.Add("basket");
            options.Scope.Add("orders");
            options.Scope.Add("webhooks");
            if (development)
            {
                options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                options.NonceCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.NonceCookie.SameSite = SameSiteMode.Lax;
            }
        });
        builder.Services.AddAuthorizationBuilder().AddPolicy("operator",
            policy => policy.RequireAuthenticatedUser().RequireClaim("shop_role", "operator"));
    }

    public static void MapAccount(this WebApplication app)
    {
        app.MapGet("/account", (HttpContext http, IAntiforgery antiforgery) =>
        {
            var shopper = HtmlEncoder.Default.Encode(http.User.Identity?.Name ?? "Shopper");
            var token = antiforgery.GetAndStoreTokens(http);
            const string catalogLink = "<p><a href=\"/operator/catalog\">Manage catalog</a> · <a href=\"/operator/orders\">Orders ready to ship</a> · <a href=\"/operator/support\">Support inbox</a></p>";
            var management = http.User.HasClaim("shop_role", "operator") ? catalogLink : "";
            return Page("Your account", $"""
                <p class="state">Authenticated shopper</p>
                <h1>{shopper}</h1>
                <p>Keycloak signed you in to the storefront.</p>
                {management}
                <form method="post" action="/account/sign-out">
                  <input type="hidden" name="{HtmlEncoder.Default.Encode(token.FormFieldName)}" value="{HtmlEncoder.Default.Encode(token.RequestToken!)}">
                  <button class="action" type="submit">Sign out</button>
                </form>
                """);
        }).RequireAuthorization();
        app.MapPost("/account/sign-out", async (HttpContext http, IAntiforgery antiforgery) =>
        {
            await antiforgery.ValidateRequestAsync(http);
            return Results.SignOut(new AuthenticationProperties { RedirectUri = "/" }, [Cookie, OpenId]);
        }).RequireAuthorization();
    }

    internal static IResult Page(string title, string body, bool wide = false, int statusCode = StatusCodes.Status200OK) => Results.Content($"""
        <!doctype html>
        <html lang="en">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>{HtmlEncoder.Default.Encode(title)} · eShopLab</title>
          <link rel="stylesheet" href="/eshop.css">
        </head>
        <body class="shop-page">
          <a class="shop-skip" href="#shop-main">Skip to content</a>
          <header class="shop-navigation"><a class="shop-brand" href="/">eShopLab<span aria-hidden="true">.</span></a><nav aria-label="Shop"><a href="/products">Catalog</a> <a href="/account">Account</a> <a href="/basket">Basket</a> <a href="/orders">Orders</a></nav></header>
          <main id="shop-main"><article class="{(wide ? "shop-wide" : "")}">{body}</article></main>
        </body>
        </html>
        """, "text/html; charset=utf-8", statusCode: statusCode);
}
