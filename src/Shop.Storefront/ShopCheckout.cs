using BasketClient = global::Shop.Basket.Contracts.Basket.BasketClient;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Shop.Basket.Contracts;

namespace Shop.Storefront;

internal static class ShopCheckout
{
    public static void MapCheckout(this WebApplication app)
    {
        app.MapGet("/checkout", async (HttpContext http, BasketClient client, IAntiforgery anti, CancellationToken ct) =>
        {
            var snapshot = await ShopBasket.Read(client, http, ct);
            if (snapshot.Lines.Count == 0) return Results.Redirect("/basket");
            return Form(http, anti, Guid.NewGuid(), snapshot.Version, new("", "", "", "", "ES"), false);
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
                return Form(http, anti, key, version, address, decline, "Enter a complete shipping address and a supported country.");
            response.EnsureSuccessStatusCode();
            var accepted = await response.Content.ReadFromJsonAsync<Accepted>(ct);
            return Results.Redirect($"/orders/{accepted!.OrderId}");
        }).RequireAuthorization();

        app.MapGet("/orders", async (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            using var orders = await OrdersClient(http, clients);
            var results = await orders.GetFromJsonAsync<Order[]>("/api/orders", ct) ?? [];
            var body = new StringBuilder("<h1>Your orders</h1>");
            if (http.Request.Query["webhook"] == "enabled") body.Append("<p>Local webhook enabled.</p>");
            body.Append($"""
                <form method="post" action="/orders/webhook">
                  {ShopBasket.HiddenToken(http, anti)}
                  <button class="shop-action" type="submit">Enable local webhook</button>
                </form>
                """);
            if (results.Length == 0) body.Append("<p>You have no orders yet.</p>");
            foreach (var order in results)
                body.Append($"<p><a href=\"/orders/{order.Id}\">{order.Id}</a> · {ShopBasket.Encode(order.Status)}</p>");
            return ShopIdentity.Page("Order history", body.ToString());
        }).RequireAuthorization();

        app.MapPost("/orders/webhook", async (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            await anti.ValidateRequestAsync(http);
            using var orders = await OrdersClient(http, clients);
            using var response = await orders.PostAsync("/api/orders/webhook", null, ct);
            response.EnsureSuccessStatusCode();
            return Results.Redirect("/orders?webhook=enabled");
        }).RequireAuthorization();

        app.MapGet("/orders/{id:guid}", async (Guid id, int? poll, HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            using var orders = await OrdersClient(http, clients);
            using var response = await orders.GetAsync($"/api/orders/{id}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return Results.NotFound();
            response.EnsureSuccessStatusCode();
            var order = (await response.Content.ReadFromJsonAsync<Order>(ct))!;
            var body = new StringBuilder($"<h1>Order {ShopBasket.Encode(order.Status)}</h1><p>Order ID <code>{order.Id}</code></p>");
            if (order.Reason is { } reason) body.Append($"<p>{ShopBasket.Encode(reason)}</p>");
            foreach (var line in order.Lines)
                body.Append($"<p>{ShopBasket.Encode(line.Name)} × {line.Quantity} · {ShopBasket.Encode(ShopCatalogClient.Price(line.PriceMinor, line.Currency))}</p>");
            body.Append($"<p>Total <strong>{ShopBasket.Encode(ShopCatalogClient.Price(order.TotalMinor, order.Lines.FirstOrDefault()?.Currency ?? "EUR"))}</strong></p>");
            if (order.History is { Length: > 0 })
            {
                body.Append("<h2>Order timeline</h2><ol>");
                foreach (var item in order.History)
                    body.Append($"<li>{ShopBasket.Encode(item.Status)}</li>");
                body.Append("</ol>");
            }
            if (order.Status == "Submitted")
                body.Append(ActionForm(http, anti, id, "cancel", "Cancel order"));
            if (order.Status == "Paid" && app.Environment.IsDevelopment())
                body.Append(ActionForm(http, anti, id, "simulate-shipment", "Simulate shipment"));
            var attempts = Math.Clamp(poll ?? 0, 0, 75);
            if ((order.Status is "Submitted" or "AwaitingValidation" or "StockConfirmed") && attempts < 75)
                body.Append($"<script>setTimeout(() => location.replace('/orders/{id}?poll={attempts + 1}'), 1500)</script>");
            body.Append("<p><a href=\"/orders\">Order history</a></p>");
            return ShopIdentity.Page("Order details", body.ToString());
        }).RequireAuthorization();

        app.MapPost("/orders/{id:guid}/{action}", async (Guid id, string action, HttpContext http,
            IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            if (action != "cancel" && (action != "simulate-shipment" || !app.Environment.IsDevelopment()))
                return Results.NotFound();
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

    private static IResult Form(HttpContext http, IAntiforgery anti, Guid key, string version, Shipping address, bool decline, string? error = null)
    {
        var warning = error is null ? "" : $"<p role=\"alert\">{ShopBasket.Encode(error)}</p>";
        var token = ShopBasket.HiddenToken(http, anti);
        return ShopIdentity.Page("Checkout", $"""
            <h1>Checkout</h1>
            {warning}
            <form method="post" action="/checkout">
              {token}
              <input type="hidden" name="checkoutKey" value="{key}">
              <input type="hidden" name="basketVersion" value="{ShopBasket.Encode(version)}">
              {Field("recipient", "Name", address.Recipient, "name")}
              {Field("street", "Street address", address.Street, "street-address")}
              {Field("city", "City", address.City, "address-level2")}
              {Field("postalCode", "Postal code", address.PostalCode, "postal-code")}
              {Field("countryCode", "Country code", address.CountryCode, "country")}
              <label><input name="decline" type="checkbox" {(decline ? "checked" : "")}> Simulate a declined payment</label>
              <button type="submit" class="shop-action">Place demo order</button>
            </form>
            """);
    }

    private static string Field(string id, string label, string value, string autocomplete) =>
        $"<label for=\"{id}\">{label}</label><input name=\"{id}\" id=\"{id}\" value=\"{ShopBasket.Encode(value)}\" autocomplete=\"{autocomplete}\" maxlength=\"150\" required>";

    private static async Task<HttpClient> OrdersClient(HttpContext http, IHttpClientFactory clients)
    {
        var client = clients.CreateClient("orders");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await ShopBasket.AccessToken(http));
        return client;
    }

    private sealed record Shipping(string Recipient, string Street, string City, string PostalCode, string CountryCode);
    private sealed record Accepted(Guid OrderId);
    private sealed record Order(Guid Id, string Status, string? Reason, Line[] Lines, long TotalMinor, HistoryItem[]? History);
    private sealed record HistoryItem(string Status);
    private sealed record Line(string Name, int Quantity, int PriceMinor, string Currency);
}
