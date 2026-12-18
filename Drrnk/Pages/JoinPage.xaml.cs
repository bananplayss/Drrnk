namespace Drrnk.Pages;

public partial class JoinPage : ContentPage
{
	public JoinPage()
	{
		InitializeComponent();
	}

	// The party code is 5 digits. The number keyboard can still offer "." or "-", so keep digits only.
	private void OnCodeTextChanged(object? sender, TextChangedEventArgs e)
	{
		var digits = new string((e.NewTextValue ?? "").Where(char.IsAsciiDigit).ToArray());
		if (digits != e.NewTextValue)
			CodeEntry.Text = digits;
	}

	// Mockup navigation only: no network, the code is not checked.
	private async void OnJoinTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("lobby", new Dictionary<string, object> { ["role"] = "player" });

	private async void OnSettingTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("profile");

	private async void OnBackTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("..");
}
