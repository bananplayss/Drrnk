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
		// The answer is saved on the phone, so the gate shows only on first launch.
		if (Profile.AgeConfirmed)
			await Shell.Current.GoToAsync("//home");
	}

	private async void OnAdultTapped(object? sender, TappedEventArgs e)
	{
		Profile.AgeConfirmed = true;
		await Shell.Current.GoToAsync("//home");
	}

	private void OnUnderageTapped(object? sender, TappedEventArgs e)
	{
		QuestionPanel.IsVisible = false;
		UnderagePanel.IsVisible = true;
	}

	private void OnCloseAppTapped(object? sender, TappedEventArgs e) => Application.Current?.Quit();
}
