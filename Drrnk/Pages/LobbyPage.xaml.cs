namespace Drrnk.Pages;

// One row in the lobby's player list (mockup sample data).
public record LobbyPlayer(string Name, string Avatar, int Photos, int Quests)
{
	public string Stats => $"{Photos} photos · {Quests} quests";
}

public partial class LobbyPage : ContentPage, IQueryAttributable
{
	// Mockup sample data: no network yet.
	private const string SampleCode = "12345";

	private static readonly LobbyPlayer[] SamplePlayers =
	[
		new("Sophia", "avatar_1.png", 0, 0),
		new("Ethan", "avatar_2.png", 0, 0),
		new("Olivia", "avatar_3.png", 0, 0),
		new("Mia", "avatar_1.png", 0, 0),
		new("Liam", "avatar_2.png", 0, 0),
		new("Emma", "avatar_3.png", 0, 0),
	];

	public LobbyPage()
	{
		InitializeComponent();
		CodeLabel.Text = string.Join("  ", SampleCode.ToCharArray());
		BindableLayout.SetItemsSource(PlayerList, SamplePlayers);
	}

	// "role" is "host" (from Party setup) or "player" (from Join). Only the host can start the party.
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		var isHost = query.TryGetValue("role", out var role) && role as string == "host";
		StartButton.IsVisible = isHost;
		WaitingLabel.IsVisible = !isHost;
		SuggestButton.IsVisible = !isHost && MockParty.AllowSuggestions;
	}

	private void OnSuggestTapped(object? sender, TappedEventArgs e)
	{
		SuggestEditor.Text = "";
		SuggestStatus.IsVisible = false;
		SuggestOverlay.IsVisible = true;
	}

	private void OnSuggestTextChanged(object? sender, TextChangedEventArgs e) => SuggestStatus.IsVisible = false;

	// One suggestion at a time; the sheet stays open so the next one can be written.
	// Mockup: it lands in the in-memory list the host's Custom quests editor shows.
	private void OnSendSuggestionTapped(object? sender, TappedEventArgs e)
	{
		var text = (SuggestEditor.Text ?? "").Trim();
		if (MockQuests.Validate(text) is { } error)
		{
			ShowSuggestStatus(error, "#D93A48");
			return;
		}

		var name = string.IsNullOrEmpty(MockProfile.Name) ? "A player" : MockProfile.Name;
		MockQuests.Suggestions.Add(new QuestSuggestion(name, MockProfile.Photo, text));
		SuggestEditor.Text = "";
		ShowSuggestStatus("Sent to the host ✓", "#2FBF71");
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
		// Android back closes the suggestion sheet first.
		if (SuggestOverlay.IsVisible)
		{
			SuggestOverlay.IsVisible = false;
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
	}

	private async void OnSelfTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("profile");

	private async void OnCodeTapped(object? sender, TappedEventArgs e)
	{
		await Clipboard.Default.SetTextAsync(SampleCode);
		CopiedLabel.Opacity = 1;
		await Task.Delay(1500);
		await CopiedLabel.FadeToAsync(0, 300);
	}

	// Mockup navigation only.
	private async void OnStartPartyTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("quest", new Dictionary<string, object> { ["role"] = "host" });

	// Mockup shortcut so the player view can be tested: tapping the waiting message acts as if the host started.
	// Remove when real networking arrives.
	private async void OnWaitingTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("quest", new Dictionary<string, object> { ["role"] = "player" });

	private async void OnLeaveTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("//home");
}
