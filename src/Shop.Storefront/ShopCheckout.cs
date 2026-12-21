using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;

namespace Shop.Storefront;

internal static class ShopCheckout
{
    public static void MapCheckout(this WebApplication app)
    {
        app.MapGet("/checkout", async (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            using var orders = await OrdersClient(http, clients);
            using var response = await orders.PostAsync("/api/orders/draft", null, ct);
            if (response.StatusCode == HttpStatusCode.Conflict) return Results.Redirect("/basket");
            response.EnsureSuccessStatusCode();
            var draft = (await response.Content.ReadFromJsonAsync<Review>(ct))!;
            return Form(http, anti, Guid.NewGuid(), draft.BasketVersion, new("", "", "", "", "ES"), false,
                app.Environment.IsDevelopment(), draft: draft);
        }).RequireAuthorization();

        app.MapPost("/checkout", async (HttpContext http, IAntiforgery anti, IHttpClientFactory clients, CancellationToken ct) =>
        {
            await anti.ValidateRequestAsync(http);
            var form = await http.Request.ReadFormAsync(ct);
            if (!Guid.TryParse(form["checkoutKey"].ToString(), out var key)) return Results.BadRequest();
            var version = form["basketVersion"].ToString();
            var address = new Shipping(form["recipient"].ToString(), form["street"].ToString(), form["city"].ToString(),
                form["postalCode"].ToString(), form["countryCode"].ToString());
            var decline = app.Environment.IsDevelopment() && form["decline"] == "on";
            using var orders = clients.CreateClient("orders");
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
            {
                Content = JsonContent.Create(new { basketVersion = version, shippingAddress = address, decline })
            };
            request.Headers.Add("Idempotency-Key", key.ToString());
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await ShopBasket.AccessToken(http));
            using var response = await orders.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Conflict)
                return ShopBasket.HtmlConflict("Checkout could not use this basket snapshot. Review your basket and try again.", "/basket");
            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                using var reviewRequest = new HttpRequestMessage(HttpMethod.Post, "/api/orders/draft");
                reviewRequest.Headers.Authorization = request.Headers.Authorization;
                using var reviewResponse = await orders.SendAsync(reviewRequest, ct);
                var draft = reviewResponse.IsSuccessStatusCode
                    ? await reviewResponse.Content.ReadFromJsonAsync<Review>(ct) : null;
                return Form(http, anti, key, version, address, decline, app.Environment.IsDevelopment(),
                    "Enter a complete shipping address and a supported country.", draft?.BasketVersion == version ? draft : null);
            }
            response.EnsureSuccessStatusCode();
            var accepted = await response.Content.ReadFromJsonAsync<Accepted>(ct);
            return Results.Redirect($"/orders/{accepted!.OrderId}");
        }).RequireAuthorization();

        app.MapGet("/orders", async (HttpContext http, IHttpClientFactory clients, CancellationToken ct) =>
        {
            using var orders = await OrdersClient(http, clients);
            var results = await orders.GetFromJsonAsync<Order[]>("/api/orders", ct) ?? [];
            var body = new StringBuilder("<h1>Your orders</h1>");
            body.Append("<p><a href=\"/webhooks\">Manage webhooks</a></p>");
            if (results.Length == 0)
                body.Append("<p>You have no orders yet.</p><a class=\"shop-action\" href=\"/products\">Browse the catalog</a>");
            body.Append("<ul class=\"shop-order-list\">");
            foreach (var order in results)
                body.Append($"""
                    <li><a href="/orders/{order.Id}">
                        <span><strong>Order {order.Id.ToString()[..8].ToUpperInvariant()}</strong><small>{order.Id}</small></span>
                        <span class="shop-order-state">{ShopBasket.Encode(DisplayStatus(order.Status))}</span>
                    </a></li>
                    """);
            body.Append("</ul>");
            return ShopIdentity.Page("Order history", body.ToString(), wide: true);
        }).RequireAuthorization();

        app.MapGet("/orders/{id:guid}", async (Guid id, int? poll, HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            using var orders = await OrdersClient(http, clients);
            using var response = await orders.GetAsync($"/api/orders/{id}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return Results.NotFound();
            response.EnsureSuccessStatusCode();
            var order = (await response.Content.ReadFromJsonAsync<Order>(ct))!;
            var body = new StringBuilder($"""
                <h1>Order {ShopBasket.Encode(DisplayStatus(order.Status))}</h1>
                <p class="shop-order-reference">Order ID <code>{order.Id}</code></p>
                """);
            if (order.Reason is { } reason) body.Append($"<p class=\"shop-notice\">{ShopBasket.Encode(reason)}</p>");
            body.Append("<div class=\"shop-purchase-layout\"><section aria-labelledby=\"order-items\"><h2 id=\"order-items\">Items</h2><ul class=\"shop-review-lines\">");
            foreach (var line in order.Lines)
                body.Append(ReviewLine(line));
            body.Append($"</ul><p class=\"shop-summary-total\"><span>Total</span><strong>{ShopBasket.Encode(ShopCatalogClient.Price(order.TotalMinor, order.Lines.FirstOrDefault()?.Currency ?? "EUR"))}</strong></p></section>");
            if (order.History is { Length: > 0 })
            {
                body.Append("<section class=\"shop-summary\" aria-labelledby=\"order-timeline\"><h2 id=\"order-timeline\">Order timeline</h2><ol class=\"shop-timeline\">");
                for (var index = 0; index < order.History.Length; index++)
                {
                    var current = index == order.History.Length - 1 ? " aria-current=\"step\"" : "";
                    body.Append($"<li{current}>{ShopBasket.Encode(DisplayStatus(order.History[index].Status))}</li>");
                }
                body.Append("</ol></section>");
            }
            body.Append("</div>");
            if (order.Status == "Submitted")
                body.Append(ActionForm(http, anti, id, "cancel", "Cancel order"));
            var attempts = Math.Clamp(poll ?? 0, 0, 75);
            if ((order.Status is "Submitted" or "AwaitingValidation" or "StockConfirmed") && attempts < 75)
                body.Append($"<script>setTimeout(() => location.replace('/orders/{id}?poll={attempts + 1}'), 1500)</script>");
            body.Append($"<p><a href=\"/orders/{id:D}/support\">Get order help</a> · <a href=\"/orders\">Order history</a></p>");
            return ShopIdentity.Page("Order details", body.ToString(), wide: true);
        }).RequireAuthorization();

        app.MapPost("/orders/{id:guid}/{action}", async (Guid id, string action, HttpContext http,
            IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            if (action != "cancel") return Results.NotFound();
            await anti.ValidateRequestAsync(http);
            using var orders = await OrdersClient(http, clients);
            using var response = await orders.PostAsync($"/api/orders/{id}/{action}", null, ct);
            if (response.StatusCode == HttpStatusCode.Conflict)
                return ShopBasket.HtmlConflict("The order changed. Review its current status before trying again.", $"/orders/{id}");
            if (response.StatusCode == HttpStatusCode.NotFound) return Results.NotFound();
            response.EnsureSuccessStatusCode();
            return Results.Redirect($"/orders/{id}");
        }).RequireAuthorization();
    }

    private static string ActionForm(HttpContext http, IAntiforgery anti, Guid id, string action, string label) =>
        $"<form method=\"post\" action=\"/orders/{id}/{action}\">{ShopBasket.HiddenToken(http, anti)}<button class=\"shop-action\">{label}</button></form>";

    private static IResult Form(HttpContext http, IAntiforgery anti, Guid key, string version, Shipping address,
        bool decline, bool demo, string? error = null, Review? draft = null)
    {
        var warning = error is null ? "" : $"<p class=\"shop-notice\" role=\"alert\">{ShopBasket.Encode(error)}</p>";
        var demoOption = demo
            ? $"<label class=\"shop-checkbox\"><input name=\"decline\" type=\"checkbox\" {(decline ? "checked" : "")}> Simulate a declined payment</label>"
            : "";
        var token = ShopBasket.HiddenToken(http, anti);
        var review = new StringBuilder();
        if (draft is not null)
        {
            review.Append("<aside class=\"shop-summary\" aria-labelledby=\"checkout-review\"><h2 id=\"checkout-review\">Checkout review</h2><ul class=\"shop-review-lines\">");
            foreach (var line in draft.Lines)
                review.Append(ReviewLine(line));
            var currency = draft.Lines.FirstOrDefault()?.Currency ?? "EUR";
            review.Append($"</ul><p class=\"shop-summary-total\"><span>Estimated total</span><strong>{ShopBasket.Encode(ShopCatalogClient.Price(draft.TotalMinor, currency))}</strong></p><a href=\"/basket\">Edit basket</a></aside>");
        }
        return ShopIdentity.Page("Checkout", $"""
            <h1>Checkout</h1>
            {warning}
            <form class="shop-purchase-layout shop-checkout-form" method="post" action="/checkout">
              {token}
              <input type="hidden" name="checkoutKey" value="{key}">
              <input type="hidden" name="basketVersion" value="{ShopBasket.Encode(version)}">
              <div class="shop-shipping-form">
                <h2>Shipping address</h2>
                {Field("recipient", "Name", address.Recipient, "name")}
                {Field("street", "Street address", address.Street, "street-address")}
                <div class="shop-address-row">
                  {Field("city", "City", address.City, "address-level2")}
                  {Field("postalCode", "Postal code", address.PostalCode, "postal-code")}
                </div>
                {Field("countryCode", "Country code", address.CountryCode, "country")}
                {demoOption}
              </div>
              {review}
              <div class="shop-submit"><button type="submit" class="shop-action">Place demo order</button></div>
            </form>
            """, wide: true);
    }

    private static string Field(string id, string label, string value, string autocomplete) =>
        $"<div><label for=\"{id}\">{label}</label><input name=\"{id}\" id=\"{id}\" value=\"{ShopBasket.Encode(value)}\" autocomplete=\"{autocomplete}\" maxlength=\"150\" required></div>";

    private static string ReviewLine(Line line) =>
        $"<li><span>{ShopBasket.Encode(line.Name)} × {line.Quantity}</span><strong>{ShopBasket.Encode(ShopCatalogClient.Price(line.PriceMinor * (long)line.Quantity, line.Currency))}</strong></li>";

    internal static string DisplayStatus(string status) => status switch
    {
        "AwaitingValidation" => "Awaiting validation",
        "StockConfirmed" => "Stock confirmed",
        _ => status
    };

    internal static async Task<HttpClient> OrdersClient(HttpContext http, IHttpClientFactory clients)
    {
        var client = clients.CreateClient("orders");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await ShopBasket.AccessToken(http));
        return client;
    }

    private sealed record Shipping(string Recipient, string Street, string City, string PostalCode, string CountryCode);
    private sealed record Accepted(Guid OrderId);
    private sealed record Review(string BasketVersion, Line[] Lines, long TotalMinor);
    private sealed record Order(Guid Id, string Status, string? Reason, Line[] Lines, long TotalMinor, HistoryItem[]? History);
    private sealed record HistoryItem(string Status);
    private sealed record Line(string Name, int Quantity, int PriceMinor, string Currency);
}
