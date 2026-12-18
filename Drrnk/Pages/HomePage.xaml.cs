namespace Drrnk.Pages;

public partial class HomePage : ContentPage
{
	public HomePage()
	{
		InitializeComponent();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		AvatarInitial.Text = MockProfile.Initial(MockProfile.Name);
		AvatarImage.Source = MockProfile.Photo;
		AvatarImage.IsVisible = MockProfile.Photo is not null;
	}

	// Mockup navigation only.
	private async void OnAvatarTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("profile");
	private async void OnStartTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("setup");
	private async void OnJoinTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("join");
	private async void OnBundlesTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("shop");
}
