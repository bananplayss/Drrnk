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
		AvatarInitial.Text = Profile.Initial(Profile.Name);
		AvatarImage.Source = Profile.Photo;
		AvatarImage.IsVisible = Profile.Photo is not null;
	}

	private async void OnAvatarTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("profile");
	private async void OnStartTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("setup");
	private async void OnJoinTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("join");
	private async void OnBundlesTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("shop");
	private async void OnPartyLogTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("partylog");
}
