namespace Drrnk.Pages;

public partial class PartySettingsPage : ContentPage
{
	private static readonly Color SelectedStroke = Color.FromArgb("#F28C28");

	public PartySettingsPage()
	{
		InitializeComponent();
		SuggestionsSwitch.IsToggled = MockParty.AllowSuggestions;
		ShowSwitchThumb();
		ShowInterval();
	}

	// Mockup: changes apply immediately (kept in memory).
	private void OnIntervalTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is QuestInterval interval)
		{
			MockParty.Interval = interval;
			ShowInterval();
		}
	}

	private void ShowInterval()
	{
		var selected = MockParty.Interval;
		LowBox.Stroke = selected == QuestInterval.Low ? SelectedStroke : Colors.Transparent;
		MediumBox.Stroke = selected == QuestInterval.Medium ? SelectedStroke : Colors.Transparent;
		HighBox.Stroke = selected == QuestInterval.High ? SelectedStroke : Colors.Transparent;
		IntervalHint.Text = $"A new quest about every {MockParty.Minutes(selected)} minutes.";
	}

	private void OnSuggestionsToggled(object? sender, ToggledEventArgs e)
	{
		MockParty.AllowSuggestions = e.Value;
		ShowSwitchThumb();
	}

	// Green knob when on, white when off, so the off state doesn't look half on.
	private void ShowSwitchThumb() =>
		SuggestionsSwitch.ThumbColor = SuggestionsSwitch.IsToggled ? Color.FromArgb("#2FBF71") : Colors.White;

	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
