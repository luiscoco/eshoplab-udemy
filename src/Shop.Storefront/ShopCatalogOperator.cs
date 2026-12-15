using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;

namespace Shop.Storefront;

internal static class ShopCatalogOperator
{
    public static void MapCatalogOperator(this WebApplication app)
    {
        var management = app.MapGroup("/operator/catalog").RequireAuthorization("operator");
        management.MapGet("", async (int? page, HttpContext http, ShopCatalogClient catalog, IAntiforgery anti, CancellationToken ct) =>
        {
            var number = Math.Clamp(page ?? 1, 1, 1_000_000);
            var response = await catalog.List(null, number, ct: ct);
            var html = new StringBuilder("<h1>Manage catalog</h1><h2>Add product</h2>");
            html.Append(Form(http, anti, null));
            html.Append("<h2>Published products</h2>");
            foreach (var item in response?.Items ?? [])
                html.Append($"<p><a href=\"/operator/catalog/{item.Id}\">{ShopBasket.Encode(item.Name)}</a></p>");
            if (number > 1)
                html.Append($"<p><a href=\"/operator/catalog?page={number - 1}\">Previous page</a></p>");
            if (response is not null && number * response.PageSize < response.Total)
                html.Append($"<p><a href=\"/operator/catalog?page={number + 1}\">Next page</a></p>");
            return ShopIdentity.Page("Manage catalog", html.ToString());
        });

        management.MapGet("/{id:guid}", async (Guid id, HttpContext http, ShopCatalogClient catalog, IAntiforgery anti, CancellationToken ct) =>
        {
            var item = await catalog.Find(id, ct);
            if (item is null) return Results.NotFound();
            return ShopIdentity.Page("Edit product", $"<h1>Edit product</h1>{Form(http, anti, item)}" + $"""
                <form method="post" action="/operator/catalog/{id}/remove">
                  {ShopBasket.HiddenToken(http, anti)}
                  <button class="shop-action" type="submit">Retire product</button>
                </form>
                """);
        });
        management.MapPost("", (HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
            Save(http, clients, anti, null, ct));
        management.MapPost("/{id:guid}", (Guid id, HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
            Save(http, clients, anti, id, ct));
        management.MapPost("/{id:guid}/remove", async (Guid id, HttpContext http, IHttpClientFactory clients, IAntiforgery anti, CancellationToken ct) =>
        {
            await anti.ValidateRequestAsync(http);
            using var api = await Authorized(http, clients);
            using var response = await api.DeleteAsync($"/api/v1/products/{id}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return Results.NotFound();
            response.EnsureSuccessStatusCode();
            return Results.Redirect("/operator/catalog");
        });
    }

    private static async Task<IResult> Save(HttpContext http, IHttpClientFactory clients, IAntiforgery anti, Guid? id, CancellationToken ct)
    {
        await anti.ValidateRequestAsync(http);
        var form = await http.Request.ReadFormAsync(ct);
        if (!int.TryParse(form["priceMinor"], out var price)) return Results.BadRequest();
        using var api = await Authorized(http, clients);
        using var request = new HttpRequestMessage(id is null ? HttpMethod.Post : HttpMethod.Put,
            id is null ? "/api/v1/products" : $"/api/v1/products/{id}")
        {
            Content = JsonContent.Create(new
            {
                sku = form["sku"].ToString(), name = form["name"].ToString(), category = form["type"].ToString(),
                brand = form["brand"].ToString(), description = form["description"].ToString(), priceMinor = price
            })
        };
        using var response = await api.SendAsync(request, ct);
        if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.BadRequest)
            return ShopBasket.HtmlConflict("Check the fields and use a unique SKU.", id is null ? "/operator/catalog" : $"/operator/catalog/{id}");
        response.EnsureSuccessStatusCode();
        return Results.Redirect("/operator/catalog");
    }

    private static async Task<HttpClient> Authorized(HttpContext http, IHttpClientFactory clients)
    {
        var client = clients.CreateClient("catalog-operator");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await ShopBasket.AccessToken(http));
        return client;
    }

    private static string Form(HttpContext http, IAntiforgery anti, ShopProduct? product)
    {
        var action = product is null ? "/operator/catalog" : $"/operator/catalog/{product.Id}";
        return $"""
            <form method="post" action="{action}">
              {ShopBasket.HiddenToken(http, anti)}
              {Field("sku", "SKU", product?.Sku, 40)}
              {Field("name", "Product name", product?.Name, 160)}
              {Field("type", "Product type", product?.Category, 100)}
              {Field("brand", "Brand", product?.Brand, 100)}
              {Field("description", "Description", product?.Description, 1600, required: false)}
              <label>Price in euro cents <input name="priceMinor" type="number" min="0" value="{product?.PriceMinor ?? 0}" required></label>
              <button class="shop-action" type="submit">Save product</button>
            </form>
            """;
    }

    private static string Field(string name, string label, string? value, int max, bool required = true) =>
        $"<label>{label}<input name=\"{name}\" maxlength=\"{max}\" value=\"{ShopBasket.Encode(value ?? "")}\" {(required ? "required" : "")}></label>";
}
