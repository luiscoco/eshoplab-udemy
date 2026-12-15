namespace Shop.Mobile;

public class AppShell : Shell
{
	public AppShell()
	{
		Title = "Shop.Mobile";

		Items.Add(new ShellContent
		{
			Title = "Home",
			Route = nameof(MainPage),
			ContentTemplate = new DataTemplate(typeof(MainPage))
		});
	}
}
