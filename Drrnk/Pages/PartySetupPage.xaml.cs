namespace Drrnk.Pages;

public partial class PartySetupPage : ContentPage
{
	private static readonly Color SelectedStroke = Color.FromArgb("#F28C28");

	public PartySetupPage()
	{
		InitializeComponent();
		Select("Normal");
	}

	// Display only: highlights the tapped preset. Nothing is saved, and paid presets are not locked in the mockup.
	private void OnPresetTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is string preset)
			Select(preset);
	}

	private void Select(string preset)
	{
		foreach (var (name, card) in new[] { ("Normal", CardNormal), ("Friendly", CardFriendly), ("Wild", CardWild), ("Custom", CardCustom) })
			card.Stroke = name == preset ? SelectedStroke : Colors.Transparent;

		// The Custom preset uses only custom quests, so the box is on and locked.
		// With other presets it starts off and the host can turn it on to mix custom quests in.
		var custom = preset == "Custom";
		UseCustomCheck.IsChecked = custom;
		UseCustomCheck.IsEnabled = !custom;
		UseCustomLabel.Opacity = custom ? 0.6 : 1;
	}

	private void OnUseCustomLabelTapped(object? sender, TappedEventArgs e)
	{
		if (UseCustomCheck.IsEnabled)
			UseCustomCheck.IsChecked = !UseCustomCheck.IsChecked;
	}

	// Mockup navigation only.
	private async void OnEditTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("customquests");
	private async void OnSettingTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("partysettings");
	private async void OnStartPartyTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("lobby", new Dictionary<string, object> { ["role"] = "host" });
	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
