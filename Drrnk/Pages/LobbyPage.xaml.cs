using Drrnk.Server;

namespace Drrnk.Pages;

// The lobby shows the party from the server and updates live: players joining, leaving or changing their profile,
// and (for the host) quest suggestions. When the party starts, everyone moves to the quest screen.
public partial class LobbyPage : ContentPage
{
	private readonly IPartyService _party = Backend.Party;
	private bool _busy;
	private bool _visible;
	private bool _startPending;

	public LobbyPage()
	{
		InitializeComponent();
		var code = _party.Current?.Code ?? "";
		CodeLabel.Text = string.Join("  ", code.ToCharArray());

		// Listen while the lobby exists, also while the player is editing their profile on top of it.
		_party.PlayersChanged += ShowPlayers;
		_party.SuggestionsChanged += ShowSuggestions;
		_party.PartyStarted += OnPartyStarted;
	}

	private void StopListening()
	{
		_party.PlayersChanged -= ShowPlayers;
		_party.SuggestionsChanged -= ShowSuggestions;
		_party.PartyStarted -= OnPartyStarted;
	}

	private PartyPlayer? Me => _party.Current?.Players.FirstOrDefault(p => p.Id == _party.MyId);
	private bool IsHost => Me?.IsHost == true;

	// The party started while the player was on the profile screen: move on once the lobby is fully back
	// (navigating from OnAppearing, while the page is still animating in, gets ignored).
	protected override async void OnNavigatedTo(NavigatedToEventArgs args)
	{
		base.OnNavigatedTo(args);
		if (_startPending)
			await GoToQuest();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_visible = true;
		var allowSuggestions = _party.Current?.Settings.AllowSuggestions == true;
		StartButton.IsVisible = IsHost;
		WaitingLabel.IsVisible = !IsHost;
		SuggestButton.IsVisible = !IsHost && allowSuggestions;
		SuggestionsButton.IsVisible = IsHost && allowSuggestions;
		ShowPlayers();
		ShowSuggestions();
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_visible = false;
	}

	// Your own row on top, everyone else below.
	private void ShowPlayers()
	{
		if (_party.Current is not { } party || Me is not { } me)
			return;

		SelfName.Text = me.Info.Name == "" ? "You" : $"{me.Info.Name} (you)";
		SelfInitial.Text = me.Initial;
		SelfPhoto.Source = me.Photo;
		SelfPhoto.IsVisible = me.HasPhoto;
		SelfParties.Text = me.PartiesText;
		SelfHostIcon.IsVisible = me.IsHost;
		SelfDiceIcon.IsVisible = me.AllIn;
		SelfCrownIcon.IsVisible = me.ShowVip;
		SelfLogIcon.IsVisible = me.ShowLog;

		BindableLayout.SetItemsSource(PlayerList, party.Players.Where(p => p.Id != me.Id).ToList());
	}

	// --- Host: review suggestions. They only arrive while the party is in the lobby. ---

	private void ShowSuggestions()
	{
		var suggestions = _party.Suggestions;
		BindableLayout.SetItemsSource(SuggestionList, suggestions);
		SuggestionsButtonLabel.Text = suggestions.Count == 0 ? "💡 Suggestions" : $"💡 Suggestions ({suggestions.Count})";
		NoSuggestionsLabel.IsVisible = suggestions.Count == 0;
	}

	private void OnSuggestionsTapped(object? sender, TappedEventArgs e)
	{
		SuggestionsError.IsVisible = false;
		SuggestionsOverlay.IsVisible = true;
	}

	private void OnCloseSuggestionsTapped(object? sender, TappedEventArgs e) => SuggestionsOverlay.IsVisible = false;

	// ✓ saves the quest to the host's custom quests. It's used in this party only if "Use custom quests" is on.
	private async void OnAcceptTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not QuestSuggestion suggestion)
			return;
		if (CustomQuests.All.Count >= CustomQuests.MaxCount)
		{
			ShowSuggestionsError($"You can have up to {CustomQuests.MaxCount} custom quests");
			return;
		}
		if (await RemoveSuggestion(suggestion))
			CustomQuests.All.Insert(0, suggestion.Text);
	}

	private async void OnDeclineTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is QuestSuggestion suggestion)
			await RemoveSuggestion(suggestion);
	}

	private async Task<bool> RemoveSuggestion(QuestSuggestion suggestion)
	{
		if (_busy)
			return false;
		_busy = true;
		try
		{
			await _party.RemoveSuggestionAsync(suggestion.Id);
			return true;
		}
		catch (PartyException ex)
		{
			ShowSuggestionsError(ex.Message);
			return false;
		}
		finally
		{
			_busy = false;
		}
	}

	private void ShowSuggestionsError(string message)
	{
		SuggestionsError.Text = message;
		SuggestionsError.IsVisible = true;
	}

	// --- Players: suggest a quest, one at a time ---

	private void OnSuggestTapped(object? sender, TappedEventArgs e)
	{
		SuggestEditor.Text = "";
		SuggestStatus.IsVisible = false;
		SuggestOverlay.IsVisible = true;
	}

	private void OnSuggestTextChanged(object? sender, TextChangedEventArgs e) => SuggestStatus.IsVisible = false;

	// The sheet stays open so the next one can be written.
	private async void OnSendSuggestionTapped(object? sender, TappedEventArgs e)
	{
		if (_busy)
			return;
		var text = (SuggestEditor.Text ?? "").Trim();
		if (CustomQuests.Validate(text) is { } error)
		{
			ShowSuggestStatus(error, "#FF8A94");
			return;
		}

		_busy = true;
		SendSuggestionButton.Opacity = 0.5;
		try
		{
			await _party.SendSuggestionAsync(text);
			SuggestEditor.Text = "";
			ShowSuggestStatus("Sent to the host ✓", "#7FE3A9");
		}
		catch (PartyException ex)
		{
			ShowSuggestStatus(ex.Message, "#FF8A94");
		}
		finally
		{
			_busy = false;
			SendSuggestionButton.Opacity = 1;
		}
	}

	private void ShowSuggestStatus(string message, string color)
	{
		SuggestStatus.Text = message;
		SuggestStatus.TextColor = Color.FromArgb(color);
		SuggestStatus.IsVisible = true;
	}

	private void OnCloseSuggestTapped(object? sender, TappedEventArgs e)
	{
		SuggestEditor.Unfocus();
		SuggestOverlay.IsVisible = false;
	}

	// --- Starting and leaving ---

	private async void OnStartPartyTapped(object? sender, TappedEventArgs e)
	{
		if (_busy)
			return;
		_busy = true;
		StartButton.Opacity = 0.5;
		try
		{
			// Players' phones pick quests from the host's custom quests too, so they go with the start.
			var custom = _party.Current?.Settings.UseCustomQuests == true ? CustomQuests.All.ToList() : [];
			await _party.StartPartyAsync(custom); // PartyStarted moves everyone on
		}
		catch (PartyException ex)
		{
			await DisplayAlertAsync("Couldn't start", ex.Message, "OK");
		}
		finally
		{
			_busy = false;
			StartButton.Opacity = 1;
		}
	}

	// Starting the party counts as one more party played, for the host and the players.
	private async void OnPartyStarted()
	{
		Profile.Parties++;
		_startPending = true;
		if (_visible)
			await GoToQuest();
	}

	private async Task GoToQuest()
	{
		_startPending = false;
		StopListening();
		var role = IsHost ? "host" : "player";
		await Shell.Current.GoToAsync("quest", new Dictionary<string, object> { ["role"] = role });
	}

	private async void OnLeaveTapped(object? sender, TappedEventArgs e) => await Leave();

	private async Task Leave()
	{
		if (_busy)
			return;
		_busy = true;
		StopListening();
		await _party.LeavePartyAsync();
		await Shell.Current.GoToAsync("//home");
	}

	// Android back closes an open sheet first; otherwise it leaves the party, like "Leave party".
	protected override bool OnBackButtonPressed()
	{
		if (SuggestOverlay.IsVisible || SuggestionsOverlay.IsVisible)
		{
			SuggestOverlay.IsVisible = false;
			SuggestionsOverlay.IsVisible = false;
			return true;
		}
		_ = Leave();
		return true;
	}

	private async void OnSelfTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("profile");

	private async void OnCodeTapped(object? sender, TappedEventArgs e)
	{
		if (_party.Current is not { } party)
			return;
		await Clipboard.Default.SetTextAsync(party.Code);
		CopiedLabel.Opacity = 1;
		await Task.Delay(1500);
		await CopiedLabel.FadeToAsync(0, 300);
	}
}
