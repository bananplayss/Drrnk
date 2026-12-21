using Drrnk.Quests;
using Drrnk.Server;

namespace Drrnk.Pages;

// The party is running. Every phone works out the quest times and its own quests from the start info the server sent
// (start time, seed, custom quests), so nothing here needs the network except sending photos.
public partial class ActiveQuestPage : ContentPage, IQueryAttributable
{
	private readonly IPartyService _party = Backend.Party;
	private readonly QuestSchedule _schedule;
	private readonly PlayerQuests _quests;
	private readonly IDispatcherTimer _timer;

	private readonly string _partyId;
	private readonly DateTimeOffset _endsAt; // the automatic end, 24 hours after the start
	private bool _isHost;
	private int _number = -1;       // the quest running now (0 = the first one, right at the start)
	private bool _skipped;          // each player can skip one quest per party
	private bool _done;             // the current quest was submitted
	private string? _photo;         // the taken photo, in the app's temporary folder until it's submitted
	private bool _busy;
	private bool _stopped;          // the party ended or the player left
	private int _doneNumber = -1;   // the last quest a photo was sent for (saved, like the skip, for reopening the app)
	private string? _lastQuest;

	public ActiveQuestPage()
	{
		InitializeComponent();
		var party = _party.Current ?? throw new InvalidOperationException("No party");
		var start = party.Start ?? throw new InvalidOperationException("The party hasn't started");

		_schedule = new QuestSchedule(start.Time, party.Settings.Interval, start.Seed);
		var pool = QuestPool.For(party.Settings, start.CustomQuests);
		_quests = new PlayerQuests(pool, start.Seed, _party.MyId ?? "");
		_partyId = party.Id;
		_endsAt = start.Time + PartyLimits.AutoEnd;

		// Back in the party after the app was closed: the skip and the sent photo are remembered.
		var saved = RunningParty.Get();
		if (saved?.PartyId == party.Id)
		{
			_skipped = saved.Skipped;
			_doneNumber = saved.DoneNumber;
			_lastQuest = saved.LastQuest;
		}

		_timer = Dispatcher.CreateTimer();
		_timer.Interval = TimeSpan.FromSeconds(1);
		_timer.Tick += (_, _) => Tick();
		Tick();
		if (_lastQuest is not null)
		{
			LastQuestLabel.Text = $"Last quest ✓  {_lastQuest}";
			LastQuestLabel.IsVisible = true;
		}
		SaveState();

		_ = QuestNotifications.ScheduleAsync(_schedule, _number, start.Time + PartyLimits.AutoEnd);
		_party.PartyEnded += OnPartyEnded;
	}

	// "role" is "host" (START PARTY in the lobby) or "player". The host ends the party, a player leaves it.
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		_isHost = query.TryGetValue("role", out var role) && role as string == "host";
		EndPartyButton.IsVisible = _isHost;
		LeavePartyButton.IsVisible = !_isHost;
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		if (_stopped)
			return;
		Tick();
		_timer.Start();
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_timer.Stop();
	}

	// Every second: count down Party Time, and switch to the next quest when it arrives.
	// The quest number comes from the clock, so it's right again after the phone was asleep.
	private void Tick()
	{
		var now = DateTimeOffset.UtcNow;
		var number = _schedule.NumberAt(now);
		if (number != _number)
			ShowQuest(number);

		// The last quest: the party ends before another one would come, so Party Time counts down to the end.
		var next = _schedule.TimeOf(number + 1);
		var last = next >= _endsAt;
		PartyEndsLabel.IsVisible = last;
		var left = (last ? _endsAt : next) - now;
		PartyTimeLabel.Text = TimeSpan.FromSeconds(Math.Ceiling(Math.Max(0, left.TotalSeconds))).ToString(@"hh\:mm\:ss");
	}

	// After a skip, every later quest moves one place along the player's list, so the skipped quest never comes back.
	private string CurrentQuest => _quests.Get(_number + (_skipped ? 1 : 0));

	// A new quest arrived: a photo that wasn't submitted belongs to the old quest, so it's thrown away.
	private void ShowQuest(int number)
	{
		_number = number;
		_done = number == _doneNumber;
		DiscardPhoto();
		QuestLabel.Text = CurrentQuest;
		DoneLabel.IsVisible = _done;
		ShowSkip();
	}

	private void SaveState() => RunningParty.Save(new RunningPartyInfo(_partyId, _party.MyId ?? "", _skipped, _doneNumber, _lastQuest));

	private void ShowSkip()
	{
		SkipLabel.IsVisible = !_done;
		SkipLabel.Text = _skipped ? "No skips left" : "Skip quest (1 left)";
		SkipLabel.TextDecorations = _skipped ? TextDecorations.None : TextDecorations.Underline;
		SkipLabel.TextColor = Color.FromArgb(_skipped ? "#8A8A8A" : "#FF8A94");
	}

	// Swaps to the next quest in the player's list. Quest times don't change.
	private void OnSkipTapped(object? sender, TappedEventArgs e)
	{
		if (_skipped || _done || _busy)
			return;
		_skipped = true;
		SaveState();
		DiscardPhoto();
		QuestLabel.Text = CurrentQuest;
		ShowSkip();
	}

	private async void OnCameraTapped(object? sender, TappedEventArgs e)
	{
		if (_done)
			return;
		var number = _number;
		var taken = await Camera.TakePhotoAsync(Camera.QuestPhotoSize);
		if (taken is null)
			return;
		// The next quest arrived while the camera was open: this photo was for the old one.
		if (number != _number || _done)
		{
			Camera.Delete(taken);
			return;
		}
		_photo = taken;
		ShowPhoto();
	}

	// × throws the photo away so a new one can be taken.
	private void OnDiscardTapped(object? sender, TappedEventArgs e) => DiscardPhoto();

	private void DiscardPhoto()
	{
		Camera.Delete(_photo);
		_photo = null;
		ShowPhoto();
	}

	// A quest can only be submitted with a photo. Once the server has it, the phone's copy is deleted.
	// If sending fails, the photo stays so it can be sent again.
	private async void OnSubmitTapped(object? sender, TappedEventArgs e)
	{
		if (_photo is null || _busy)
			return;
		_busy = true;
		SubmitButton.Opacity = 0.5;
		var number = _number;
		var quest = QuestLabel.Text;
		try
		{
			await _party.SubmitPhotoAsync(quest, _schedule.TimeOf(number), _photo);
			Camera.Delete(_photo);
			_photo = null;
			LastQuestLabel.Text = $"Last quest ✓  {quest}";
			LastQuestLabel.IsVisible = true;
			_doneNumber = number;
			_lastQuest = quest;
			SaveState();
			// It was sent for this quest even if the next one arrived meanwhile; then the new quest is already showing.
			if (number == _number)
			{
				_done = true;
				DoneLabel.IsVisible = true;
				ShowSkip();
			}
			ShowPhoto();
		}
		catch (PartyException ex)
		{
			await DisplayAlertAsync("Couldn't send the photo", ex.Message, "OK");
		}
		finally
		{
			_busy = false;
			SubmitButton.Opacity = 1;
		}
	}

	private void ShowPhoto()
	{
		PhotoImage.Source = _photo;
		CameraButton.IsVisible = _photo is null && !_done;
		PhotoPreview.IsVisible = _photo is not null;
	}

	// Host: ends the party for everyone; voting opens.
	private async void OnEndPartyTapped(object? sender, TappedEventArgs e) => await EndParty();

	private async Task EndParty()
	{
		if (_busy)
			return;
		_busy = true;
		try
		{
			await _party.EndPartyAsync(); // PartyEnded stops the quests and opens the results
		}
		catch (PartyException ex)
		{
			await DisplayAlertAsync("Couldn't end the party", ex.Message, "OK");
		}
		finally
		{
			_busy = false;
		}
	}

	// The party ended (the host ended it, or 24 hours passed): no more quests, everyone moves to the results.
	// If the app isn't on screen, a notification says so. (The real app gets it from the server through Firebase.)
	private async void OnPartyEnded()
	{
		StopQuests();
		if (App.InBackground)
			await QuestNotifications.ShowPartyEndedAsync();
		await Shell.Current.GoToAsync("results", new Dictionary<string, object> { ["party"] = _partyId });
	}

	// Android back doesn't go back to the lobby: it asks to end the party (host) or leave it (player).
	protected override bool OnBackButtonPressed()
	{
		Dispatcher.Dispatch(async () =>
		{
			if (_busy || _stopped)
				return;
			var ok = _isHost
				? await DisplayAlertAsync("End party?", "The party ends for everyone and voting opens.", "End party", "Cancel")
				: await DisplayAlertAsync("Leave party?", "You won't get more quests or see the results.", "Leave", "Cancel");
			if (!ok)
				return;
			if (_isHost)
				await EndParty();
			else
				await Leave();
		});
		return true;
	}

	// Player: leaves the party. Players who leave early don't see the results.
	private async void OnLeaveTapped(object? sender, TappedEventArgs e) => await Leave();

	private async Task Leave()
	{
		if (_busy)
			return;
		_busy = true;
		StopQuests();
		await _party.LeavePartyAsync();
		await Shell.Current.GoToAsync("//home");
	}

	private void StopQuests()
	{
		_stopped = true;
		_party.PartyEnded -= OnPartyEnded;
		_timer.Stop();
		DiscardPhoto();
		QuestNotifications.CancelAll();
		RunningParty.Clear();
	}
}
