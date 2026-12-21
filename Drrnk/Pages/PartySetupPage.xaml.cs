using Drrnk.Quests;
using Drrnk.Server;

namespace Drrnk.Pages;

public partial class PartySetupPage : ContentPage
{
	private static readonly Color SelectedStroke = Color.FromArgb("#F28C28");

	private Preset _preset = Preset.Normal;
	private bool _busy;

	public PartySetupPage()
	{
		InitializeComponent();
	}

	// Locks follow the packs you own; they can change in the Shop (debug switch), so check again each time.
	protected override void OnAppearing()
	{
		base.OnAppearing();
		var owned = Packs.Owned;
		WildLock.IsVisible = !owned.HasPaidPresets;
		CustomLock.IsVisible = !(owned.HasPaidPresets && owned.HasCustomQuests);
		if (IsLocked(_preset))
			_preset = Preset.Normal;
		Select(_preset);
	}

	// Wild needs the VIP Pack (or All-in). Custom uses only custom quests, so it needs All-in.
	private static bool IsLocked(Preset preset) => preset switch
	{
		Preset.Wild => !Packs.Owned.HasPaidPresets,
		Preset.Custom => !Packs.Owned.HasCustomQuests,
		_ => false,
	};

	// Tapping a locked preset opens the Shop.
	private async void OnPresetTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not string name || !Enum.TryParse<Preset>(name, out var preset))
			return;
		if (IsLocked(preset))
		{
			await Shell.Current.GoToAsync("shop");
			return;
		}
		Select(preset);
	}

	private void Select(Preset preset)
	{
		_preset = preset;
		SetupError.IsVisible = false;
		foreach (var (p, card) in new[] { (Preset.Normal, CardNormal), (Preset.Friendly, CardFriendly), (Preset.Wild, CardWild), (Preset.Custom, CardCustom) })
			card.Stroke = p == preset ? SelectedStroke : Colors.Transparent;

		// The Custom preset uses only custom quests, so the box is on and locked.
		// With other presets it starts off and the host can turn it on to mix custom quests in (needs All-in).
		var custom = preset == Preset.Custom;
		UseCustomCheck.IsChecked = custom;
		UseCustomCheck.IsEnabled = !custom;
		UseCustomLabel.Opacity = custom ? 0.6 : 1;
	}

	private void OnUseCustomLabelTapped(object? sender, TappedEventArgs e)
	{
		if (UseCustomCheck.IsEnabled)
			UseCustomCheck.IsChecked = !UseCustomCheck.IsChecked;
	}

	// Without All-in, ticking the box opens the Shop instead.
	private async void OnUseCustomChanged(object? sender, CheckedChangedEventArgs e)
	{
		if (e.Value && !Packs.Owned.HasCustomQuests)
		{
			UseCustomCheck.IsChecked = false;
			await Shell.Current.GoToAsync("shop");
		}
	}

	private async void OnStartPartyTapped(object? sender, TappedEventArgs e)
	{
		if (_busy)
			return;
		if (UseCustomCheck.IsChecked && CustomQuests.All.Count == 0)
		{
			ShowError("Add at least one custom quest (Edit)");
			return;
		}

		// Suggestions need All-in (accepted ones become custom quests).
		var allowSuggestions = NextParty.AllowSuggestions && Packs.Owned.HasCustomQuests;
		var settings = new PartySettings(_preset, NextParty.Interval, allowSuggestions, UseCustomCheck.IsChecked);
		_busy = true;
		StartButton.Opacity = 0.5;
		try
		{
			await QuestNotifications.AskPermissionAsync();
			await Backend.Party.CreatePartyAsync(settings, Profile.Info);
			await Shell.Current.GoToAsync("lobby");
		}
		catch (PartyException ex)
		{
			ShowError(ex.Message);
		}
		finally
		{
			_busy = false;
			StartButton.Opacity = 1;
		}
	}

	private void ShowError(string message)
	{
		SetupError.Text = message;
		SetupError.IsVisible = true;
	}

	private async void OnEditTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("customquests");
	private async void OnSettingTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("partysettings");
	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
