namespace Shop.Mobile;
public sealed partial class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new NavigationPage(new MainPage())) { Title = "eShopLab Mobile", Width = 900, Height = 670 };
}
