namespace Drrnk.Pages;

public partial class AgeGatePage : ContentPage
{
	public AgeGatePage()
	{
		InitializeComponent();
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		// Mockup: the answer is kept in memory only, so the gate shows at every app start.
		// Prototype phase: saved with Preferences, so it shows only on first launch.
		if (MockProfile.AgeConfirmed)
			await Shell.Current.GoToAsync("//home");
	}

	private async void OnAdultTapped(object? sender, TappedEventArgs e)
	{
		MockProfile.AgeConfirmed = true;
		await Shell.Current.GoToAsync("//home");
	}

	private void OnUnderageTapped(object? sender, TappedEventArgs e)
	{
		QuestionPanel.IsVisible = false;
		UnderagePanel.IsVisible = true;
	}

	private void OnCloseAppTapped(object? sender, TappedEventArgs e) => Application.Current?.Quit();
}
