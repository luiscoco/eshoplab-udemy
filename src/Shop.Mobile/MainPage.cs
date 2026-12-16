namespace Shop.Mobile;

public sealed class MainPage : ContentPage
{
    private readonly VerticalStackLayout panel = new() { Padding = 24, Spacing = 16 };
    private readonly ShopSession session = new();
    private CancellationTokenSource? signingIn;
    private Item[] catalog = [];

    public MainPage()
    {
        Title = "eShopLab";
        Content = new ScrollView { Content = panel };
        Loaded += async (_, _) =>
        {
            if (panel.Children.Count == 0) await LoadCatalog();
        };
    }

    private async Task LoadCatalog()
    {
        Reset("eShopLab catalog");
        panel.Children.Add(Action("Reload catalog", LoadCatalog));
        AddAccountActions();
        try
        {
            const int pageSize = 12;
            var items = new List<Item>();
            for (var page = 1; ; page++)
            {
                var result = await session.Catalog<CatalogPage>($"/api/v1/products?page={page}&pageSize={pageSize}");
                items.AddRange(result.Items);
                if (result.Items.Length < pageSize || (long)page * pageSize >= result.Total)
                    break;
            }
            catalog = [.. items];
            Heading($"{catalog.Length} products", 18);
            foreach (var item in catalog)
                panel.Children.Add(Action($"{item.Name} · {Money(item.PriceMinor, item.Currency)}", () => ShowDetails(item.Id)));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            Heading("Unable to load the catalog. Check the gateway and reload.", 18);
        }
    }

    private void AddAccountActions()
    {
        if (session.SignedIn)
        {
            panel.Children.Add(Action("Basket", ShowBasket));
            panel.Children.Add(Action("Order history", ShowOrders));
            panel.Children.Add(Action("Sign out", async () =>
            {
                session.SignOut();
                await LoadCatalog();
            }));
        }
        else panel.Children.Add(Action("Sign in", SignIn));
    }

    private async Task SignIn()
    {
        using var attempt = new CancellationTokenSource();
        signingIn = attempt;
        Reset("Sign in");
        panel.Children.Add(Action("Cancel sign-in", () =>
        {
            signingIn?.Cancel();
            return Task.CompletedTask;
        }));
        try
        {
            await session.SignIn((code, url) =>
            {
                Heading(code, 36);
                Heading("Enter this code in your browser and approve access to your basket and orders.", 18);
                return Browser.Default.OpenAsync(url, BrowserLaunchMode.External);
            }, attempt.Token);
        }
        catch (OperationCanceledException) when (attempt.IsCancellationRequested)
        {
            await LoadCatalog();
            return;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or InvalidOperationException)
        {
            await DisplayAlertAsync("Sign-in ended", "Check the identity service or request a new code.", "OK");
        }
        finally
        {
            signingIn = null;
        }
        await LoadCatalog();
    }

    private async Task ShowDetails(Guid id)
    {
        var item = await session.Catalog<Detail>($"/api/v1/products/{id}");
        var bytes = await session.Picture(item.ImageUrl);
        Reset(item.Name);
        var image = new Image
        {
            Source = ImageSource.FromStream(() => new MemoryStream(bytes, writable: false)),
            HeightRequest = 270, Aspect = Aspect.AspectFit,
            HorizontalOptions = LayoutOptions.Start
        };
        SemanticProperties.SetDescription(image, item.AltText);
        panel.Children.Add(image);
        Heading(item.Description, 18);
        if (session.SignedIn)
            panel.Children.Add(Action("Add to basket", async () =>
            {
                var basket = await session.Send<Basket>(HttpMethod.Get, "basket");
                var existing = basket.Lines.SingleOrDefault(line => line.ProductId == id);
                await Replace(basket, id, (existing?.Quantity ?? 0) + 1);
            }));
        else panel.Children.Add(Action("Sign in", SignIn));
        panel.Children.Add(Action("Back to catalog", LoadCatalog));
    }

    private async Task ShowBasket()
    {
        var basket = await session.Send<Basket>(HttpMethod.Get, "basket");
        Reset("Your basket");
        foreach (var line in basket.Lines)
        {
            var name = catalog.FirstOrDefault(item => item.Id == line.ProductId)?.Name ?? line.ProductId.ToString();
            Heading($"{name} · Quantity {line.Quantity}", 18);
            panel.Children.Add(Action("Increase quantity", () => Replace(basket, line.ProductId, line.Quantity + 1)));
            panel.Children.Add(Action(line.Quantity == 1 ? "Remove item" : "Decrease quantity",
                () => Replace(basket, line.ProductId, line.Quantity - 1)));
        }
        if (basket.Lines.Length > 0) panel.Children.Add(Action("Review checkout", Review));
        else Heading("Your basket is empty.", 18);
        panel.Children.Add(Action("Back to catalog", LoadCatalog));
    }

    private async Task Replace(Basket basket, Guid productId, int quantity)
    {
        var lines = basket.Lines.Where(line => line.ProductId != productId).ToList();
        if (quantity > 0) lines.Add(new BasketLine(productId, quantity));
        await session.Send<Basket>(HttpMethod.Put, "basket", new Basket(basket.Version, lines.ToArray()));
        await ShowBasket();
    }

    private async Task Review()
    {
        var draft = await session.Send<Draft>(HttpMethod.Post, "orders/draft");
        Reset("Review checkout");
        foreach (var line in draft.Lines)
            Heading($"{line.Quantity} × {line.Name} · {Money(line.PriceMinor, line.Currency)} each", 18);
        Heading($"Total {Money(draft.TotalMinor, draft.Lines.First().Currency)}", 22);
        var recipient = Field("Recipient");
        var street = Field("Street address");
        var city = Field("City");
        var postalCode = Field("Postal code");
        var countryCode = Field("Country code (ES, FR, DE, IT, PT, NL, IE)");
        var key = Guid.NewGuid();
        Shipping? submittedAddress = null;
        panel.Children.Add(Action("Place order", async () =>
        {
            if (submittedAddress is null)
            {
                var candidate = new Shipping(recipient.Text?.Trim() ?? "", street.Text?.Trim() ?? "",
                    city.Text?.Trim() ?? "", postalCode.Text?.Trim() ?? "", countryCode.Text?.Trim().ToUpperInvariant() ?? "");
                var addressFields = new[] { candidate.Recipient, candidate.Street, candidate.City, candidate.PostalCode };
                if (addressFields.Any(value => value.Length is 0 or > 150) ||
                    candidate.CountryCode is not ("ES" or "FR" or "DE" or "IT" or "PT" or "NL" or "IE"))
                    throw new InvalidOperationException("Enter a complete shipping address and a supported country code.");
                submittedAddress = candidate;
                foreach (var field in new[] { recipient, street, city, postalCode, countryCode }) field.IsReadOnly = true;
            }
            var order = await session.Send<CheckoutReceipt>(HttpMethod.Post, "orders",
                new { draft.BasketVersion, shippingAddress = submittedAddress }, key);
            await ShowOrder(order.OrderId);
        }));
        panel.Children.Add(Action("Back to basket", ShowBasket));
    }

    private async Task ShowOrders()
    {
        var orders = await session.Send<Order[]>(HttpMethod.Get, "orders");
        Reset("Order history");
        if (orders.Length == 0) Heading("No orders yet.", 18);
        foreach (var order in orders)
            panel.Children.Add(Action($"{order.Id.ToString()[..8]} · {order.Status}", () => ShowOrder(order.Id)));
        panel.Children.Add(Action("Back to catalog", LoadCatalog));
    }

    private async Task ShowOrder(Guid id)
    {
        var order = await session.Send<Order>(HttpMethod.Get, $"orders/{id}");
        Reset("Order status");
        Heading(order.Status, 22);
        Heading(order.Id.ToString(), 16);
        panel.Children.Add(Action("Refresh status", () => ShowOrder(id)));
        panel.Children.Add(Action("Order history", ShowOrders));
        panel.Children.Add(Action("Back to catalog", LoadCatalog));
    }

    private void Reset(string title)
    {
        panel.Children.Clear();
        Heading(title, 34);
    }

    private void Heading(string text, double size) => panel.Children.Add(new Label
        { Text = text, FontSize = size, FontAttributes = size >= 22 ? FontAttributes.Bold : FontAttributes.None });

    private Entry Field(string label)
    {
        var entry = new Entry { Placeholder = label };
        SemanticProperties.SetDescription(entry, label);
        panel.Children.Add(entry);
        return entry;
    }

    private Button Action(string label, Func<Task> onClick)
    {
        var button = new Button { Text = label, FontSize = 17 };
        button.Clicked += async (_, _) =>
        {
            button.IsEnabled = false;
            try { await onClick(); }
            catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or InvalidOperationException)
            {
                var message = exception is InvalidOperationException ? exception.Message
                    : "The shop service is unavailable. Try again.";
                await DisplayAlertAsync("eShopLab", message, "OK");
                if (!session.SignedIn && !label.StartsWith("Sign in", StringComparison.Ordinal)) await LoadCatalog();
            }
            finally { button.IsEnabled = true; }
        };
        return button;
    }

    private static string Money(long minor, string currency) => $"{minor / 100m:0.00} {currency}";
    private sealed record CatalogPage(int Total, Item[] Items);
    private sealed record Item(Guid Id, string Name, int PriceMinor, string Currency);
    private sealed record Detail(string Name, string Description, string ImageUrl, string AltText);
    private sealed record Basket(string Version, BasketLine[] Lines);
    private sealed record BasketLine(Guid ProductId, int Quantity);
    private sealed record Draft(string BasketVersion, QuoteLine[] Lines, long TotalMinor);
    private sealed record QuoteLine(string Name, int Quantity, int PriceMinor, string Currency);
    private sealed record Shipping(string Recipient, string Street, string City, string PostalCode, string CountryCode);
    private sealed record CheckoutReceipt(Guid OrderId);
    private sealed record Order(Guid Id, string Status);
}
