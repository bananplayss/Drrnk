using Drrnk.Quests;
using Drrnk.Server;

namespace Drrnk.Pages;

public partial class AgeGatePage : ContentPage
{
	public AgeGatePage()
	{
		InitializeComponent();
		// The answer is saved on the phone, so the gate shows only on first launch.
		QuestionPanel.IsVisible = !Profile.AgeConfirmed;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (Profile.AgeConfirmed)
			await OpenAsync();
	}

	// Where the app opens. If Android closed the app during a party (swiped away, or an "Only this time" permission
	// ran out), it returns to the party; if the party ended meanwhile, to its results. Otherwise Home.
	// The server is contacted only when this phone was in a running party (first-launch rule).
	private static async Task OpenAsync()
	{
		var saved = RunningParty.Get();
		if (saved is null)
		{
			QuestNotifications.CancelAll(); // leftovers from a party that's gone
			await Shell.Current.GoToAsync("//home");
			return;
		}

		var party = Backend.Party;
		try
		{
			if (await party.ReconnectAsync(saved.PartyId, saved.MyId) is { } state)
			{
				var role = state.Players.Any(p => p.Id == saved.MyId && p.IsHost) ? "host" : "player";
				await Shell.Current.GoToAsync("//home/quest", new Dictionary<string, object> { ["role"] = role });
				return;
			}
		}
		catch (PartyException)
		{
			// Can't return to it: treated like a party that's over.
		}

		RunningParty.Clear();
		QuestNotifications.CancelAll();
		try
		{
			await party.GetResultsAsync(saved.PartyId);
			await Shell.Current.GoToAsync("//home/results", new Dictionary<string, object> { ["party"] = saved.PartyId });
		}
		catch (PartyException)
		{
			await Shell.Current.GoToAsync("//home");
		}
	}

	private async void OnAdultTapped(object? sender, TappedEventArgs e)
	{
		Profile.AgeConfirmed = true;
		await Shell.Current.GoToAsync("//home");
	}

	private void OnUnderageTapped(object? sender, TappedEventArgs e)
	{
		QuestionPanel.IsVisible = false;
		UnderagePanel.IsVisible = true;
	}

	private void OnCloseAppTapped(object? sender, TappedEventArgs e) => Application.Current?.Quit();
}
