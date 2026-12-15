using System.Net.Http.Json;

namespace Shop.Mobile;

public sealed class MainPage : ContentPage
{
    private readonly VerticalStackLayout panel = new() { Padding = 24, Spacing = 16 };
    private readonly HttpClient gateway = new()
    {
        BaseAddress = new Uri(Environment.GetEnvironmentVariable("EshopMobileGateway")
            ?? "http://localhost:5186"),
    };

    public MainPage()
    {
        Title = "eShopLab Catalog";
        Content = new ScrollView { Content = panel };
        Loaded += async (_, _) => await Load();
    }

    private async Task Load()
    {
        if (panel.Children.Count > 0) return;
        panel.Children.Add(new Label { Text = "eShopLab catalog", FontSize = 34, FontAttributes = FontAttributes.Bold });
        var catalog = await gateway.GetFromJsonAsync<CatalogPage>("/api/v1/products?pageSize=12")
            ?? throw new InvalidOperationException("The product list was empty.");
        panel.Children.Add(new Label { Text = $"{catalog.Total} fixture products", FontSize = 18 });
        foreach (var item in catalog.Items)
        {
            var button = new Button { Text = item.Name, FontSize = 18 };
            button.Clicked += async (_, _) => await ShowDetails(item.Id);
            panel.Children.Add(button);
        }

    }

    private async Task ShowDetails(Guid id)
    {
        var item = await gateway.GetFromJsonAsync<Detail>($"/api/v1/products/{id}")
            ?? throw new InvalidOperationException("The requested product was missing.");
        using var photo = await gateway.GetAsync(item.ImageUrl);
        photo.EnsureSuccessStatusCode();
        var bytes = await photo.Content.ReadAsByteArrayAsync();
        var body = new VerticalStackLayout { Padding = 26, Spacing = 15 };
        body.Children.Add(new Label { Text = item.Name, FontSize = 34, FontAttributes = FontAttributes.Bold });
        var image = new Image
        {
            Source = ImageSource.FromStream(() => new MemoryStream(bytes, writable: false)),
            HeightRequest = 270, Aspect = Aspect.AspectFit,
            HorizontalOptions = LayoutOptions.Start,
        };
        SemanticProperties.SetDescription(image, item.AltText);
        body.Children.Add(image);
        body.Children.Add(new Label { Text = item.Description, FontSize = 18 });
        var detail = new ContentPage { Title = "Product details", Content = new ScrollView { Content = body } };
        await Navigation.PushAsync(detail);
    }

    private sealed record CatalogPage(int Total, Item[] Items);
    private sealed record Item(Guid Id, string Name);
    private sealed record Detail(string Name, string Description, string ImageUrl, string AltText);
}
