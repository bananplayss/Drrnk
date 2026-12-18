namespace Drrnk.Pages;

public partial class ActiveQuestPage : ContentPage, IQueryAttributable
{
	// Mockup sample quests: general party tasks, drinking never required.
	private const string SampleQuest = "Take a group photo where everyone makes their best surprised face.";
	private const string SampleQuestAfterSkip = "Find someone wearing your favourite colour and take a photo together.";

	public ActiveQuestPage()
	{
		InitializeComponent();
		QuestLabel.Text = SampleQuest;
		// Party Time starts from the host's quest interval (fixed sample, it doesn't count down in the mockup).
		PartyTimeLabel.Text = TimeSpan.FromMinutes(MockParty.Minutes(MockParty.Interval)).ToString(@"hh\:mm\:ss");
	}

	// "role" is "host" (START PARTY in the lobby) or "player". The host ends the party, a player leaves it.
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		var isHost = query.TryGetValue("role", out var role) && role as string == "host";
		EndPartyButton.IsVisible = isHost;
		LeavePartyButton.IsVisible = !isHost;
	}

	// Each player can skip one quest per party. Display only.
	private void OnSkipTapped(object? sender, TappedEventArgs e)
	{
		QuestLabel.Text = SampleQuestAfterSkip;
		SkipLabel.Text = "No skips left";
		SkipLabel.TextDecorations = TextDecorations.None;
		SkipLabel.TextColor = Color.FromArgb("#9A8A7C");
		SkipLabel.GestureRecognizers.Clear();
	}

	// The real camera comes in a later batch; here a placeholder picture stands in for the taken photo.
	private void OnCameraTapped(object? sender, TappedEventArgs e) => ShowPhoto(true);

	private void OnDiscardTapped(object? sender, TappedEventArgs e) => ShowPhoto(false);

	private void OnSubmitTapped(object? sender, TappedEventArgs e)
	{
		PhotoPreview.IsVisible = false;
		SkipLabel.IsVisible = false;
		DoneLabel.IsVisible = true;
	}

	private void ShowPhoto(bool taken)
	{
		CameraButton.IsVisible = !taken;
		PhotoPreview.IsVisible = taken;
	}

	// Mockup navigation only.
	private async void OnEndPartyTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("results");

	private async void OnLeaveTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("//home");
}
