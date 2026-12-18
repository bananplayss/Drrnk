using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Drrnk.Pages;

// One submitted photo in the results feed (mockup sample data).
public class FeedPhoto(string player, string avatar, string title, int votes) : INotifyPropertyChanged
{
	public string Player { get; } = player;
	public string Avatar { get; } = avatar;
	public string Title { get; } = title;
	public string Photo => "feed_photo_sample.png";

	public int Votes { get; private set; } = votes;
	public bool VotedByMe { get; private set; }
	public string Heart => VotedByMe ? "♥" : "♡";

	// One vote per photo: tapping again takes the vote back.
	public void ToggleVote()
	{
		VotedByMe = !VotedByMe;
		Votes += VotedByMe ? 1 : -1;
		OnPropertyChanged(nameof(Votes));
		OnPropertyChanged(nameof(Heart));
	}

	public event PropertyChangedEventHandler? PropertyChanged;
	private void OnPropertyChanged([CallerMemberName] string? name = null) =>
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public partial class ResultsPage : ContentPage
{
	// Mockup sample data. Titles come from stats; the full title list is still an open decision.
	private readonly FeedPhoto[] _photos =
	[
		new("Ethan", "avatar_2.png", "Quest master – Most quests done", 5),
		new("Sophia", "avatar_1.png", "Paparazzi – Most photos uploaded", 3),
		new("Olivia", "avatar_3.png", "Early bird – First to finish a quest", 5),
		new("Ethan", "avatar_2.png", "Quest master – Most quests done", 3),
		new("Mia", "avatar_1.png", "Team player – Most group photos", 4),
		new("Sophia", "avatar_1.png", "Paparazzi – Most photos uploaded", 2),
	];

	public ResultsPage()
	{
		InitializeComponent();
		BindableLayout.SetItemsSource(Feed, _photos);
		UpdatePodium();
	}

	private void OnVoteTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not FeedPhoto photo)
			return;
		photo.ToggleVote();
		UpdatePodium();
	}

	// Live results: the top 3 players by total votes across all their photos.
	private void UpdatePodium()
	{
		var top = _photos
			.GroupBy(p => p.Player)
			.Select(g => (Player: g.Key, g.First().Avatar, Votes: g.Sum(p => p.Votes)))
			.OrderByDescending(p => p.Votes)
			.Take(3)
			.ToArray();

		(Image Avatar, Label Name)[] places = [(AvatarFirst, NameFirst), (AvatarSecond, NameSecond), (AvatarThird, NameThird)];
		for (var i = 0; i < places.Length; i++)
		{
			var filled = i < top.Length;
			places[i].Avatar.Source = filled ? top[i].Avatar : null;
			places[i].Name.Text = filled ? top[i].Player : "";
		}
	}

	private async void OnBackTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("//home");
}
