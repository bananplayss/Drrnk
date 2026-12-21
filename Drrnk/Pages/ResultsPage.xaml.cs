using System.ComponentModel;
using System.Runtime.CompilerServices;
using Drrnk.Server;

namespace Drrnk.Pages;

// One submitted photo in the results feed. Votes come from the server and change live.
public class FeedPhoto(string id, string player, string quest, string photo) : INotifyPropertyChanged
{
	public string Id { get; } = id;
	public string Player { get; } = player;
	public string Quest { get; } = quest;
	public string Photo { get; } = photo;

	public int Votes { get; private set; }
	public bool VotedByMe { get; private set; }
	public string Subtitle { get; private set; } = "";
	public string Heart => VotedByMe ? "♥" : "♡";
	public Color HeartColor => VotedByMe ? Color.FromArgb("#FF5A6A") : Colors.White;

	public void Update(int votes, bool votedByMe, string subtitle)
	{
		Votes = votes;
		VotedByMe = votedByMe;
		Subtitle = subtitle;
		OnPropertyChanged(nameof(Votes));
		OnPropertyChanged(nameof(Subtitle));
		OnPropertyChanged(nameof(Heart));
		OnPropertyChanged(nameof(HeartColor));
	}

	// Shown at once while the vote is sent; the server's results correct it if needed.
	public void Toggle() => Update(Votes + (VotedByMe ? -1 : 1), !VotedByMe, Subtitle);

	public event PropertyChangedEventHandler? PropertyChanged;
	private void OnPropertyChanged([CallerMemberName] string? name = null) =>
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

// Party's End: every photo from the party, live votes, the top 3 on the podium and a title for everyone else.
// Opened when a party ends, or from the Party Log. Voting is open while the party exists for everyone (8 hours).
public partial class ResultsPage : ContentPage, IQueryAttributable
{
	private readonly IPartyService _party = Backend.Party;
	private readonly List<FeedPhoto> _photos = [];
	private string _partyId = "";
	private bool _fromLog;
	private bool _votingOpen;
	private bool _loading;
	private bool _reloadPending;

	// "party": the party's id. "from" = "log" when opened from the Party Log (back returns there).
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		_partyId = query.TryGetValue("party", out var id) ? id as string ?? "" : "";
		_fromLog = query.TryGetValue("from", out var from) && from as string == "log";
	}

	public ResultsPage()
	{
		InitializeComponent();
		_party.ResultsChanged += OnResultsChanged;
	}

	protected override async void OnNavigatedTo(NavigatedToEventArgs args)
	{
		base.OnNavigatedTo(args);
		await LoadAsync();
	}

	private async void OnResultsChanged() => await LoadAsync();

	// Gets the results from the server. If a change arrives while loading, loads once more afterwards.
	private async Task LoadAsync()
	{
		if (_loading)
		{
			_reloadPending = true;
			return;
		}
		_loading = true;
		try
		{
			do
			{
				_reloadPending = false;
				Show(await _party.GetResultsAsync(_partyId));
			} while (_reloadPending);
		}
		catch (PartyException ex)
		{
			await DisplayAlertAsync("Couldn't load the results", ex.Message, "OK");
		}
		finally
		{
			_loading = false;
		}
	}

	private void Show(PartyResults results)
	{
		var players = results.Players.ToDictionary(p => p.Player.Id);

		// The photos don't change after the party, so the feed is built once and then only updated.
		if (_photos.Count == 0 && results.Photos.Count > 0)
		{
			foreach (var p in results.Photos)
				_photos.Add(new FeedPhoto(p.Id, players.TryGetValue(p.PlayerId, out var owner) ? owner.Player.Name : "Player", p.Quest, p.Photo));
			BindableLayout.SetItemsSource(Feed, _photos);
		}
		foreach (var p in results.Photos)
		{
			var subtitle = players.TryGetValue(p.PlayerId, out var owner) ? Subtitle(owner) : "";
			_photos.FirstOrDefault(f => f.Id == p.Id)?.Update(p.Votes, p.VotedByMe, subtitle);
		}
		EmptyLabel.IsVisible = results.Photos.Count == 0;

		_votingOpen = results.VotingOpen;
		var left = PartyLimits.Left(results.VisibleUntil);
		WarningLabel.Text = results.InMyLog
			? $"📖 In your Party Log for {PartyLimits.Describe(PartyLimits.PaidLog)} (gone {left})."
			: $"⚠ This party is deleted {PartyLimits.Describe(PartyLimits.FreeLog)} after it ends (gone {left}).";
		if (!_votingOpen)
			WarningLabel.Text += " Voting has closed.";

		ShowPodium(results.Players.Where(p => p.Place > 0).OrderBy(p => p.Place).ToList());
	}

	private static string Subtitle(ResultPlayer player) => player.Place switch
	{
		1 => "🥇 1st place",
		2 => "🥈 2nd place",
		3 => "🥉 3rd place",
		_ => player.Title ?? "",
	};

	private void ShowPodium(IReadOnlyList<ResultPlayer> top)
	{
		(Image Avatar, Border Circle, Label Initial, Label Name)[] places =
		[
			(AvatarFirst, CircleFirst, InitialFirst, NameFirst),
			(AvatarSecond, CircleSecond, InitialSecond, NameSecond),
			(AvatarThird, CircleThird, InitialThird, NameThird),
		];
		for (var i = 0; i < places.Length; i++)
		{
			var player = i < top.Count ? top[i].Player : null;
			places[i].Avatar.Source = player?.Photo;
			places[i].Avatar.IsVisible = player?.HasPhoto == true;
			places[i].Circle.IsVisible = player is not null && !player.HasPhoto;
			places[i].Initial.Text = player?.Initial ?? "";
			places[i].Name.Text = player?.Name ?? "";
		}
	}

	private async void OnVoteTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not FeedPhoto photo)
			return;
		if (!_votingOpen)
		{
			await ShowToast("Voting has closed");
			return;
		}
		await Vote(photo, !photo.VotedByMe);
	}

	// Double-tap only likes (like Instagram); it never takes a vote back. The heart pops either way.
	private async void OnPhotoDoubleTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not FeedPhoto photo || sender is not Grid card || !_votingOpen)
			return;
		if (!photo.VotedByMe)
			_ = Vote(photo, true);

		var heart = card.Children.OfType<Label>().First(l => l.StyleId == "pop");
		heart.Scale = 0.4;
		heart.Opacity = 1;
		await heart.ScaleToAsync(1.15, 160, Easing.CubicOut);
		await heart.ScaleToAsync(1, 80);
		await Task.Delay(250);
		await heart.FadeToAsync(0, 200);
	}

	private async Task Vote(FeedPhoto photo, bool vote)
	{
		photo.Toggle();
		try
		{
			await _party.VoteAsync(_partyId, photo.Id, vote);
		}
		catch (PartyException ex)
		{
			photo.Toggle();
			await ShowToast(ex.Message);
		}
	}

	// Saves the photo to the phone's gallery (free for everyone).
	private async void OnDownloadTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not FeedPhoto photo)
			return;
		var error = await Gallery.SaveAsync(photo.Photo);
		await ShowToast(error ?? "Photo saved ✓");
	}

	private async Task ShowToast(string message)
	{
		ToastLabel.Text = message;
		SavedToast.Opacity = 1;
		await Task.Delay(1500);
		await SavedToast.FadeToAsync(0, 300);
	}

	// The party is over, so ← and Android back return to Home (or to the Party Log, when opened from there).
	private async void OnBackTapped(object? sender, TappedEventArgs e) => await GoHome();

	protected override bool OnBackButtonPressed()
	{
		_ = GoHome();
		return true;
	}

	private async Task GoHome()
	{
		_party.ResultsChanged -= OnResultsChanged;
		await Shell.Current.GoToAsync(_fromLog ? ".." : "//home");
	}
}
