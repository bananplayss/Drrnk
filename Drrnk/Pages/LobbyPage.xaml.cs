namespace Drrnk.Pages;

// One row in the lobby's player list (mockup sample data).
// Icons: gear = host; dice = All-in (it includes the other two, so only the dice shows); crown = VIP Pack; book = Party Log.
public record LobbyPlayer(string Name, string Avatar, int Parties, bool Vip = false, bool Log = false, bool AllIn = false)
{
	public bool IsHost { get; init; }
	public bool ShowVip => Vip && !AllIn;
	public bool ShowLog => Log && !AllIn;
	public string PartiesText => MockProfile.PartiesText(Parties);
}

public partial class LobbyPage : ContentPage, IQueryAttributable
{
	// Mockup sample data: no network yet.
	private const string SampleCode = "12345";

	private static readonly LobbyPlayer[] SamplePlayers =
	[
		new("Sophia", "avatar_1.png", 12, Vip: true),
		new("Ethan", "avatar_2.png", 3, AllIn: true),
		new("Olivia", "avatar_3.png", 0, Log: true),
		new("Mia", "avatar_1.png", 7, Vip: true, Log: true),
		new("Liam", "avatar_2.png", 1),
		new("Emma", "avatar_3.png", 25),
	];

	private bool _isHost;

	public LobbyPage()
	{
		InitializeComponent();
		CodeLabel.Text = string.Join("  ", SampleCode.ToCharArray());
		BindableLayout.SetItemsSource(SuggestionList, MockQuests.Suggestions);
	}

	// "role" is "host" (from Party setup) or "player" (from Join). Only the host can start the party.
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		var isHost = query.TryGetValue("role", out var role) && role as string == "host";
		_isHost = isHost;
		StartButton.IsVisible = isHost;
		WaitingLabel.IsVisible = !isHost;
		SuggestButton.IsVisible = !isHost && MockParty.AllowSuggestions;
		SuggestionsButton.IsVisible = isHost && MockParty.AllowSuggestions;
		SelfHostIcon.IsVisible = isHost;

		// Mockup: when you join as a player, the first sample player is the host.
		var players = isHost ? SamplePlayers : [SamplePlayers[0] with { IsHost = true }, .. SamplePlayers[1..]];
		BindableLayout.SetItemsSource(PlayerList, players);
		RefreshSuggestions();
	}

	// Host: review the players' suggestions. They only arrive while the party is in the lobby.
	private void OnSuggestionsTapped(object? sender, TappedEventArgs e)
	{
		SuggestionsError.IsVisible = false;
		SuggestionsOverlay.IsVisible = true;
	}

	private void OnCloseSuggestionsTapped(object? sender, TappedEventArgs e) => SuggestionsOverlay.IsVisible = false;

	// ✓ saves the quest to the host's custom quests. It's used in this party only if "Use custom quests" is on.
	private void OnAcceptTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not QuestSuggestion suggestion)
			return;
		if (MockQuests.CustomQuests.Count >= MockQuests.MaxCustomQuests)
		{
			SuggestionsError.Text = $"You can have up to {MockQuests.MaxCustomQuests} custom quests";
			SuggestionsError.IsVisible = true;
			return;
		}
		MockQuests.Suggestions.Remove(suggestion);
		MockQuests.CustomQuests.Insert(0, suggestion.Text);
		RefreshSuggestions();
	}

	private void OnDeclineTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is QuestSuggestion suggestion)
			MockQuests.Suggestions.Remove(suggestion);
		RefreshSuggestions();
	}

	private void RefreshSuggestions()
	{
		var count = MockQuests.Suggestions.Count;
		SuggestionsButtonLabel.Text = count == 0 ? "💡 Suggestions" : $"💡 Suggestions ({count})";
		NoSuggestionsLabel.IsVisible = count == 0;
	}

	private void OnSuggestTapped(object? sender, TappedEventArgs e)
	{
		SuggestEditor.Text = "";
		SuggestStatus.IsVisible = false;
		SuggestOverlay.IsVisible = true;
	}

	private void OnSuggestTextChanged(object? sender, TextChangedEventArgs e) => SuggestStatus.IsVisible = false;

	// One suggestion at a time; the sheet stays open so the next one can be written.
	// Mockup: it lands in the in-memory list the host reviews in the lobby (💡 Suggestions).
	private void OnSendSuggestionTapped(object? sender, TappedEventArgs e)
	{
		var text = (SuggestEditor.Text ?? "").Trim();
		if (MockQuests.Validate(text) is { } error)
		{
			ShowSuggestStatus(error, "#FF8A94");
			return;
		}

		var name = string.IsNullOrEmpty(MockProfile.Name) ? "A player" : MockProfile.Name;
		MockQuests.Suggestions.Add(new QuestSuggestion(name, MockProfile.Photo, text));
		SuggestEditor.Text = "";
		ShowSuggestStatus("Sent to the host ✓", "#7FE3A9");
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

	protected override bool OnBackButtonPressed()
	{
		// Android back closes an open sheet first.
		if (SuggestOverlay.IsVisible || SuggestionsOverlay.IsVisible)
		{
			SuggestOverlay.IsVisible = false;
			SuggestionsOverlay.IsVisible = false;
			return true;
		}
		return base.OnBackButtonPressed();
	}

	// Your own row reflects your profile; it refreshes when you come back from editing it.
	protected override void OnAppearing()
	{
		base.OnAppearing();
		var name = MockProfile.Name;
		SelfName.Text = string.IsNullOrEmpty(name) ? "You" : $"{name} (you)";
		SelfInitial.Text = MockProfile.Initial(name);
		SelfPhoto.Source = MockProfile.Photo;
		SelfPhoto.IsVisible = MockProfile.Photo is not null;
		SelfParties.Text = MockProfile.PartiesText(MockProfile.Parties);
	}

	private async void OnSelfTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("profile");

	private async void OnCodeTapped(object? sender, TappedEventArgs e)
	{
		await Clipboard.Default.SetTextAsync(SampleCode);
		CopiedLabel.Opacity = 1;
		await Task.Delay(1500);
		await CopiedLabel.FadeToAsync(0, 300);
	}

	// Mockup navigation only. Starting the party ends suggestions and counts as one more party played.
	private async void OnStartPartyTapped(object? sender, TappedEventArgs e)
	{
		MockProfile.Parties++;
		await Shell.Current.GoToAsync("quest", new Dictionary<string, object> { ["role"] = "host" });
	}

	// Mockup shortcut so the player view can be tested: tapping the waiting message acts as if the host started.
	// Remove when real networking arrives.
	private async void OnWaitingTapped(object? sender, TappedEventArgs e)
	{
		MockProfile.Parties++;
		await Shell.Current.GoToAsync("quest", new Dictionary<string, object> { ["role"] = "player" });
	}

	private async void OnLeaveTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("//home");
}
