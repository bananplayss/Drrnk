using Drrnk.Server;

namespace Drrnk.Pages;

public partial class PartySettingsPage : ContentPage
{
	private static readonly Color SelectedStroke = Color.FromArgb("#F28C28");

	// Set while the page shows saved values, so the switches' Toggled events don't overwrite them.
	private bool _showing;

	public PartySettingsPage()
	{
		InitializeComponent();
#if DEBUG
		TestIntervalRow.IsVisible = true;
#endif
	}

	// Packs can change in the Shop (debug switch), so check the suggestions lock each time.
	protected override void OnAppearing()
	{
		base.OnAppearing();
		_showing = true;
		var allIn = Packs.Owned.HasCustomQuests;
		SuggestionsSwitch.IsEnabled = allIn;
		SuggestionsSwitch.IsToggled = allIn && NextParty.AllowSuggestions;
		SuggestionsLock.IsVisible = !allIn;
		ShowSwitchThumb();
		ShowInterval();
		_showing = false;
	}

	// Changes apply immediately; they're sent with the party when the host creates it.
	private void OnIntervalTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is QuestInterval interval)
		{
			NextParty.Interval = interval;
			ShowInterval();
		}
	}

	private void ShowInterval()
	{
		var selected = NextParty.Interval;
		LowBox.Stroke = selected == QuestInterval.Low ? SelectedStroke : Colors.Transparent;
		MediumBox.Stroke = selected == QuestInterval.Medium ? SelectedStroke : Colors.Transparent;
		HighBox.Stroke = selected == QuestInterval.High ? SelectedStroke : Colors.Transparent;
		IntervalHint.Text = PartySettings.Describe(selected);
#if DEBUG
		var showing = _showing;
		_showing = true;
		TestIntervalSwitch.IsToggled = selected == QuestInterval.Test;
		_showing = showing;
#endif
	}

	// Debug builds only: on = a quest about every minute; off = back to Medium.
	private void OnTestIntervalToggled(object? sender, ToggledEventArgs e)
	{
#if DEBUG
		if (_showing)
			return;
		NextParty.Interval = e.Value ? QuestInterval.Test : QuestInterval.Medium;
		ShowInterval();
#endif
	}

	private void OnSuggestionsToggled(object? sender, ToggledEventArgs e)
	{
		if (!_showing)
			NextParty.AllowSuggestions = e.Value;
		ShowSwitchThumb();
	}

	// Without All-in, tapping the suggestions card opens the Shop.
	private async void OnSuggestionsCardTapped(object? sender, TappedEventArgs e)
	{
		if (!Packs.Owned.HasCustomQuests)
			await Shell.Current.GoToAsync("shop");
	}

	// Green knob when on, white when off, so the off state doesn't look half on.
	private void ShowSwitchThumb() =>
		SuggestionsSwitch.ThumbColor = SuggestionsSwitch.IsToggled ? Color.FromArgb("#2FBF71") : Colors.White;

	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
