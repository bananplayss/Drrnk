using System.Text.RegularExpressions;
using Drrnk.Quests;
using static Drrnk.Server.FakeStore;

namespace Drrnk.Server;

// Prototype only: a party server that lives inside the app, with simulated players. No network.
// Each call waits a moment like a real network would and checks its input the way the real server will.
public partial class FakePartyService : IPartyService
{
	private static readonly TimeSpan NetworkDelay = TimeSpan.FromMilliseconds(300);

	// The test code for "Party not found". Any other 5-digit code joins a simulated party.
	public const string MissingPartyCode = "00000";

	private readonly List<PartyPlayer> _players = [];
	private readonly List<QuestSuggestion> _suggestions = [];
	private PartySettings? _settings;
	private string? _partyId;
	private string? _code;
	private PartyStart? _start;
	private bool _ended;

	// Photos sent during the party. When it ends, the party moves to FakeStore (the Party Log) with them.
	private readonly List<Submission> _submissions = [];
	private bool _isHost;
	private CancellationTokenSource? _simulation;
	private CancellationTokenSource? _autoEnd;

	public PartyState? Current => _partyId is null || _code is null || _settings is null
		? null
		: new PartyState(_partyId, _code, _settings, _players.ToList(), _start);

	public string? MyId { get; private set; }

	public IReadOnlyList<QuestSuggestion> Suggestions => _suggestions.ToList();

	public event Action? PlayersChanged;
	public event Action? SuggestionsChanged;
	public event Action? PartyStarted;
	public event Action? PartyEnded;
	public event Action? ResultsChanged;

	public async Task<PartyState> CreatePartyAsync(PartySettings settings, PlayerInfo me)
	{
		await Task.Delay(NetworkDelay);
		CheckPlayer(me);
		if (settings.Preset == Preset.Custom && !settings.UseCustomQuests)
			throw new PartyException("The Custom preset needs custom quests");
		if ((settings.Preset is Preset.Wild or Preset.Custom) && !me.Packs.HasPaidPresets)
			throw new PartyException("This preset needs the VIP Pack");
		if (settings.UseCustomQuests && !me.Packs.HasCustomQuests)
			throw new PartyException("Custom quests need the All-in pack");
		if (settings.AllowSuggestions && !me.Packs.HasCustomQuests)
			throw new PartyException("Quest suggestions need the All-in pack");

		Reset();
		_settings = settings;
		_partyId = NewId();
		_code = Random.Shared.Next(10000, 100000).ToString();
		_isHost = true;
		MyId = NewId();
		_players.Add(new PartyPlayer(MyId, me, IsHost: true));
		StartSimulation(SimulateGuestsAsync);
		return Current!;
	}

	public async Task<PartyState?> JoinPartyAsync(string code, PlayerInfo me)
	{
		await Task.Delay(NetworkDelay);
		if (!CodePattern().IsMatch(code))
			throw new PartyException("The party code has 5 digits");
		CheckPlayer(me);
		if (code == MissingPartyCode)
			return null;

		Reset();
		_settings = new PartySettings(Preset.Normal, QuestInterval.Medium, AllowSuggestions: true, UseCustomQuests: false);
		_partyId = NewId();
		_code = code;
		_isHost = false;
		// A simulated host and one guest are already there.
		_players.Add(SimPlayer(0, isHost: true));
		_players.Add(SimPlayer(1));
		MyId = NewId();
		_players.Add(new PartyPlayer(MyId, me, IsHost: false));
		StartSimulation(SimulateHostedPartyAsync);
		return Current!;
	}

	public async Task LeavePartyAsync()
	{
		await Task.Delay(NetworkDelay);
		Reset();
	}

	public async Task UpdateProfileAsync(PlayerInfo me)
	{
		await Task.Delay(NetworkDelay);
		CheckPlayer(me);
		var index = _players.FindIndex(p => p.Id == MyId);
		if (index < 0)
			throw new PartyException("You're not in a party");
		_players[index] = _players[index] with { Info = me };
		SaveRunningParty();
		PlayersChanged?.Invoke();
	}

	public async Task SendSuggestionAsync(string text)
	{
		await Task.Delay(NetworkDelay);
		if (_settings is null || _isHost)
			throw new PartyException("Only players in a party can suggest quests");
		if (!_settings.AllowSuggestions)
			throw new PartyException("The host turned off suggestions");
		if (_start is not null)
			throw new PartyException("The party has started");
		if (CustomQuests.Validate(text) is { } error)
			throw new PartyException(error);
		// The simulated host receives it; nothing more to show on this phone.
	}

	public async Task RemoveSuggestionAsync(string id)
	{
		await Task.Delay(NetworkDelay);
		CheckHost();
		_suggestions.RemoveAll(s => s.Id == id);
		SuggestionsChanged?.Invoke();
	}

	public async Task StartPartyAsync(IReadOnlyList<string> customQuests)
	{
		await Task.Delay(NetworkDelay);
		CheckHost();
		if (_start is not null)
			return;
		if (_settings!.UseCustomQuests)
		{
			if (customQuests.Count == 0)
				throw new PartyException("Add at least one custom quest");
			if (customQuests.Count > CustomQuests.MaxCount)
				throw new PartyException($"You can have up to {CustomQuests.MaxCount} custom quests");
			if (customQuests.Any(q => CustomQuests.Validate(q) is not null))
				throw new PartyException("A custom quest is too short or too long");
		}
		StartNow(_settings.UseCustomQuests ? customQuests.ToList() : []);
	}

	public async Task SubmitPhotoAsync(string quest, DateTimeOffset questTime, string photoPath)
	{
		await Task.Delay(NetworkDelay);
		if (_code is null || _start is null || _ended)
			throw new PartyException("The party isn't running");
		if (string.IsNullOrWhiteSpace(quest))
			throw new PartyException("Missing quest");
		if (!File.Exists(photoPath) || Path.GetExtension(photoPath) != ".jpg")
			throw new PartyException("A quest needs a photo");

		var now = DateTimeOffset.UtcNow;
		if (questTime < _start.Time || questTime > now)
			throw new PartyException("Invalid quest time");

		// "Upload": the fake server keeps its copy in its own folder, like files on the real server's disk.
		var copy = Path.Combine(Folder, $"{Guid.NewGuid():N}.jpg");
		File.Copy(photoPath, copy);
		_submissions.Add(new Submission(NewId(), MyId!, quest.Trim(), copy, questTime, now));
		SaveRunningParty();
	}

	public async Task<PartyState?> ReconnectAsync(string partyId, string myId)
	{
		await Task.Delay(NetworkDelay);
		// The app's window was recreated but the app kept running: the party is still in memory.
		if (_partyId == partyId && MyId == myId && _start is not null)
			return _ended ? null : Current;

		var running = LoadRunning();
		if (running is null || running.Id != partyId || running.MyId != myId)
			return null;

		Reset();
		_partyId = running.Id;
		_code = running.Code;
		_settings = running.Settings;
		_start = running.Start;
		_isHost = running.IsHost;
		MyId = running.MyId;
		_players.AddRange(running.Players);
		_submissions.AddRange(running.Submissions);
		SaveRunningParty(); // Reset removed the saved copy

		// It may have ended while the app was closed (the prototype's server can't run then).
		var endsAt = _start.Time + PartyLimits.AutoEnd;
#if DEBUG
		if (!_isHost && SimHostEnd < PartyLimits.AutoEnd)
			endsAt = _start.Time + SimHostEnd;
#endif
		if (DateTimeOffset.UtcNow >= endsAt)
		{
			EndNow(endsAt);
			StartSimulation(SimulateVotesAsync);
			return null;
		}
		StartAutoEnd(_start.Time + PartyLimits.AutoEnd);
#if DEBUG
		if (!_isHost)
			StartSimulation(stop => SimulateHostEndAsync(endsAt, stop));
#endif
		return Current;
	}

	private string Folder => FolderOf(_partyId!);

	public async Task EndPartyAsync()
	{
		await Task.Delay(NetworkDelay);
		CheckHost();
		if (_ended)
			return;
		_simulation?.Cancel();
		EndNow();
		StartSimulation(SimulateVotesAsync);
	}

	public async Task<PartyResults> GetResultsAsync(string partyId)
	{
		await Task.Delay(NetworkDelay);
		return BuildResults(Visible(partyId));
	}

	public async Task VoteAsync(string partyId, string photoId, bool vote)
	{
		await Task.Delay(NetworkDelay);
		var party = Visible(partyId);
		if (!party.VotingOpen)
			throw new PartyException("Voting has closed");
		CastVote(party, party.MyId, photoId, vote);
	}

	public async Task DeletePhotoAsync(string partyId, string photoId)
	{
		await Task.Delay(NetworkDelay);
		var party = Visible(partyId);
		var photo = PhotoIn(party, photoId);
		if (photo.PlayerId != party.MyId)
			throw new PartyException("You can only delete your own photos");
		if (!party.VotingOpen)
			throw new PartyException("The results are final");

		party.Submissions.Remove(photo);
		party.Votes.Remove(photoId);
		foreach (var hidden in party.Hidden.Values)
			hidden.Remove(photoId);
		// Own photos are separate files in the party's folder (only the simulated players share one sample picture).
		if (File.Exists(photo.Photo) && Path.GetDirectoryName(photo.Photo) == FolderOf(partyId))
			File.Delete(photo.Photo);
		Save();
		ResultsChanged?.Invoke();
	}

	public async Task HidePhotoAsync(string partyId, string photoId, bool hide)
	{
		await Task.Delay(NetworkDelay);
		var party = Visible(partyId);
		var photo = PhotoIn(party, photoId);
		if (photo.PlayerId == party.MyId)
			throw new PartyException("You can't hide your own photo");
		SetHidden(party, party.MyId, photoId, hide);
		Save();
	}

	public async Task ReportPhotoAsync(string partyId, string photoId, ReportReason reason)
	{
		await Task.Delay(NetworkDelay);
		if (!Enum.IsDefined(reason))
			throw new PartyException("Pick a reason");
		var party = Visible(partyId);
		var photo = PhotoIn(party, photoId);
		if (photo.PlayerId == party.MyId)
			throw new PartyException("You can't report your own photo");
		AddReport(party, party.MyId, photoId, reason);
		Save();
	}

	// One report per player and photo (a new one replaces the old reason). Reporting also hides it for the reporter.
	private static void AddReport(StoredParty party, string reporterId, string photoId, ReportReason reason)
	{
		party.Reports.RemoveAll(r => r.PhotoId == photoId && r.ReporterId == reporterId);
		party.Reports.Add(new Report(photoId, reporterId, reason, DateTimeOffset.UtcNow));
		SetHidden(party, reporterId, photoId, true);
	}

	private static void SetHidden(StoredParty party, string playerId, string photoId, bool hide)
	{
		var hidden = party.Hidden.TryGetValue(playerId, out var h) ? h : party.Hidden[playerId] = [];
		if (hide)
			hidden.Add(photoId);
		else
			hidden.Remove(photoId);
	}

	private static Submission PhotoIn(StoredParty party, string photoId) =>
		party.Submissions.FirstOrDefault(s => s.Id == photoId) ?? throw new PartyException("This photo doesn't exist");

	public async Task<IReadOnlyList<PartyLogEntry>> GetPartyLogAsync()
	{
		await Task.Delay(NetworkDelay);
		Cleanup();
		var now = DateTimeOffset.UtcNow;
		return Parties
			.Select(p => new PartyLogEntry(p.Id, p.Start.Time, p.EndedAt, p.Players.Count, p.Submissions.Count, p.VisibleUntil(Packs.Owned)))
			.Where(e => e.VisibleUntil > now)
			.OrderByDescending(e => e.EndedAt)
			.ToList();
	}

	// A finished party this player can still see. Players who left early were never stored.
	private static StoredParty Visible(string partyId)
	{
		Cleanup();
		var party = Parties.FirstOrDefault(p => p.Id == partyId);
		if (party is null || party.VisibleUntil(Packs.Owned) <= DateTimeOffset.UtcNow)
			throw new PartyException("This party is gone from your Party Log");
		return party;
	}

	private void CastVote(StoredParty party, string voterId, string photoId, bool vote)
	{
		PhotoIn(party, photoId);
		var voters = party.Votes.TryGetValue(photoId, out var v) ? v : party.Votes[photoId] = [];
		var changed = vote ? voters.TryAdd(voterId, DateTimeOffset.UtcNow) : voters.Remove(voterId);
		if (!changed)
			return;
		Save();
		ResultsChanged?.Invoke();
	}

	// Live results: the top 3 by total votes on their photos (at least one vote; ties: whose first photo came first),
	// and a title for everyone else who stayed until the end.
	private static PartyResults BuildResults(StoredParty party)
	{
		int VotesOn(string photoId) => party.Votes.TryGetValue(photoId, out var v) ? v.Count : 0;

		var photos = party.Submissions
			.OrderBy(s => s.Time)
			.Select(s => new ResultPhoto(s.Id, s.PlayerId, s.Quest, s.Photo, s.Time, VotesOn(s.Id),
				party.Votes.TryGetValue(s.Id, out var v) && v.ContainsKey(party.MyId),
				Mine: s.PlayerId == party.MyId, HiddenByMe: party.IsHiddenBy(party.MyId, s.Id)))
			.ToList();

		var ranked = party.Players
			.Select(p => (Player: p, Votes: photos.Where(f => f.PlayerId == p.Id).Sum(f => f.Votes),
				First: photos.FirstOrDefault(f => f.PlayerId == p.Id)?.Time ?? DateTimeOffset.MaxValue))
			.OrderByDescending(p => p.Votes).ThenBy(p => p.First)
			.ToList();
		var top = ranked.Where(p => p.Votes > 0).Take(3).Select(p => p.Player.Id).ToList();

		var stats = ranked.Where(p => !top.Contains(p.Player.Id)).Select(p => Stats(party, p.Player.Id)).ToList();
		var titles = Titles.Assign(stats);

		var players = ranked
			.Select(p => new ResultPlayer(p.Player, p.Votes, top.IndexOf(p.Player.Id) + 1, titles.GetValueOrDefault(p.Player.Id)))
			.ToList();
		return new PartyResults(photos, players, party.EndedAt, party.VisibleUntil(Packs.Owned), party.VotingOpen);
	}

	private static PlayerStats Stats(StoredParty party, string playerId)
	{
		var own = party.Submissions.Where(s => s.PlayerId == playerId).OrderBy(s => s.Time).ToList();
		var given = party.Votes.Values.Where(v => v.ContainsKey(playerId)).Select(v => v[playerId]).ToList();
		return new PlayerStats(
			playerId,
			Photos: own.Count,
			QuestsDone: own.Select(s => s.QuestTime).Distinct().Count(),
			FirstPhoto: own.FirstOrDefault()?.Time,
			LastPhoto: own.LastOrDefault()?.Time,
			AverageSeconds: own.Count == 0 ? null : own.Average(s => (s.Time - s.QuestTime).TotalSeconds),
			VotesGiven: given.Count,
			VotesReachedAt: given.Count == 0 ? null : given.Max());
	}

	// --- Simulated players ---

	private static readonly (string Name, string? Avatar, int Parties, OwnedPacks Packs)[] SimPeople =
	[
		// Ethan hosts the party you join: he owns All-in, which quest suggestions need.
		("Ethan", "avatar_2.png", 3, new OwnedPacks(Vip: false, Log: false, AllIn: true)),
		("Sophia", "avatar_1.png", 12, new OwnedPacks(Vip: true, Log: false, AllIn: false)),
		("Olivia", "avatar_3.png", 0, new OwnedPacks(Vip: false, Log: true, AllIn: false)),
		("Mia", null, 7, new OwnedPacks(Vip: true, Log: true, AllIn: false)),
		("Liam", "avatar_2.png", 1, new OwnedPacks(Vip: false, Log: false, AllIn: false)),
	];

	private static PartyPlayer SimPlayer(int index, bool isHost = false)
	{
		var (name, avatar, parties, packs) = SimPeople[index];
		return new PartyPlayer($"sim{index}", new PlayerInfo(name, avatar, parties, packs), isHost);
	}

	// You host: 5 guests join over about 10 seconds, one sends a suggestion, one changes their name.
	private async Task SimulateGuestsAsync(CancellationToken stop)
	{
		for (var i = 0; i < SimPeople.Length; i++)
		{
			await Task.Delay(TimeSpan.FromSeconds(2), stop);
			if (_start is not null)
				return;
			_players.Add(SimPlayer(i));
			PlayersChanged?.Invoke();

			if (i == 2 && _settings!.AllowSuggestions)
			{
				_suggestions.Add(new QuestSuggestion(NewId(), "Olivia", "avatar_3.png",
					"Find two people with the same shoes and take a photo."));
				SuggestionsChanged?.Invoke();
			}
		}

		await Task.Delay(TimeSpan.FromSeconds(3), stop);
		Rename("sim4", "Liam 🎉");
	}

	// You joined: 3 more guests join, one changes their name, then the host starts after about 20 seconds.
	private async Task SimulateHostedPartyAsync(CancellationToken stop)
	{
		for (var i = 2; i < SimPeople.Length; i++)
		{
			await Task.Delay(TimeSpan.FromSeconds(3), stop);
			_players.Add(SimPlayer(i));
			PlayersChanged?.Invoke();
		}

		await Task.Delay(TimeSpan.FromSeconds(3), stop);
		Rename("sim4", "Liam 🎉");

		await Task.Delay(TimeSpan.FromSeconds(8), stop);
		StartNow([]);

#if DEBUG
		await SimulateHostEndAsync(_start!.Time + SimHostEnd, stop);
#endif
	}

#if DEBUG
	// Debug builds only: the simulated host ends a joined party after 3 minutes, so the player's results can be tested.
	private static readonly TimeSpan SimHostEnd = TimeSpan.FromMinutes(3);

	private async Task SimulateHostEndAsync(DateTimeOffset at, CancellationToken stop)
	{
		var wait = at - DateTimeOffset.UtcNow;
		if (wait > TimeSpan.Zero)
			await Task.Delay(wait, stop);
		if (EndNow())
			await SimulateVotesAsync(stop);
	}
#endif

	// After the party: the simulated players like photos now and then, over about 15 seconds.
	// Debug builds: one of them also reports a photo, so reports can be checked in parties.json.
	private async Task SimulateVotesAsync(CancellationToken stop)
	{
		var party = Parties.FirstOrDefault(p => p.Id == _partyId);
		if (party is null)
			return;
		var voters = party.Players.Where(p => p.Id.StartsWith("sim")).ToList();
		for (var i = 0; i < 10 && voters.Count > 0 && party.Submissions.Count > 0; i++)
		{
			await Task.Delay(TimeSpan.FromSeconds(1.5), stop);
			var voter = voters[Random.Shared.Next(voters.Count)];
			var photo = party.Submissions[Random.Shared.Next(party.Submissions.Count)];
			CastVote(party, voter.Id, photo.Id, vote: true);
		}
#if DEBUG
		var reporter = voters.FirstOrDefault();
		var reported = party.Submissions.FirstOrDefault(s => s.PlayerId != reporter?.Id);
		if (reporter is not null && reported is not null)
		{
			AddReport(party, reporter.Id, reported.Id, ReportReason.Other);
			Save();
		}
#endif
	}

	// When the party ends, each simulated player has sent 1 to 3 photos (the same sample picture) during it.
	private void AddSimulatedPhotos(DateTimeOffset endedAt)
	{
		var sample = SamplePhoto();
		if (sample is null)
			return;
		var pool = QuestPool.For(_settings!, _start!.CustomQuests);
		var length = endedAt - _start.Time;
		foreach (var player in _players.Where(p => p.Id.StartsWith("sim")))
		{
			for (var i = Random.Shared.Next(1, 4); i > 0; i--)
			{
				var time = _start.Time + length * Random.Shared.NextDouble();
				var questTime = time - (time - _start.Time) * Random.Shared.NextDouble();
				_submissions.Add(new Submission(NewId(), player.Id, pool[Random.Shared.Next(pool.Count)], sample, questTime, time));
			}
		}
	}

	// The simulated players' photo: the app's sample feed picture, copied once into the fake server's folder.
	private string? SamplePhoto()
	{
#if ANDROID
		var path = Path.Combine(Folder, "sample.png");
		if (File.Exists(path))
			return path;
		var context = Android.App.Application.Context;
		var id = context.Resources!.GetIdentifier("feed_photo_sample", "drawable", context.PackageName);
		if (id == 0)
			return null;
		using var input = context.Resources.OpenRawResource(id);
		using var output = File.Create(path);
		input.CopyTo(output);
		return path;
#else
		return null;
#endif
	}

	private void Rename(string id, string name)
	{
		var index = _players.FindIndex(p => p.Id == id);
		if (index < 0)
			return;
		_players[index] = _players[index] with { Info = _players[index].Info with { Name = name } };
		PlayersChanged?.Invoke();
	}

	// The simulation runs on the main thread (it's started from it), so events reach the pages there.
	private void StartSimulation(Func<CancellationToken, Task> simulation)
	{
		_simulation = new CancellationTokenSource();
		var stop = _simulation.Token;
		MainThread.BeginInvokeOnMainThread(async () =>
		{
			try
			{
				await simulation(stop);
			}
			catch (OperationCanceledException)
			{
				// The party was left or ended.
			}
		});
	}

	// --- Helpers ---

	// The start time and a shared seed: every phone works out the same quest times from them.
	// The party ends by itself PartyLimits.AutoEnd (24 hours) later.
	private void StartNow(IReadOnlyList<string> customQuests)
	{
		_start = new PartyStart(DateTimeOffset.UtcNow, Random.Shared.Next(), customQuests);
		_suggestions.Clear(); // suggestions are lobby-only
		StartAutoEnd(_start.Time + PartyLimits.AutoEnd);
		SaveRunningParty();
		PartyStarted?.Invoke();
	}

	private void StartAutoEnd(DateTimeOffset at)
	{
		_autoEnd = new CancellationTokenSource();
		var stop = _autoEnd.Token;
		MainThread.BeginInvokeOnMainThread(async () =>
		{
			try
			{
				await Task.Delay(at - DateTimeOffset.UtcNow, stop);
			}
			catch (OperationCanceledException)
			{
				return; // ended earlier or left
			}
			_simulation?.Cancel();
			if (EndNow())
				StartSimulation(SimulateVotesAsync);
		});
	}

	// Ends the party once: the simulated players' photos are added and the party moves to the Party Log.
	// at: when it ended, if that was earlier than now (it ended while the app was closed).
	// Returns false if it had already ended.
	private bool EndNow(DateTimeOffset? at = null)
	{
		if (_ended || _partyId is null || _start is null)
			return false;
		_ended = true;
		_autoEnd?.Cancel();
		var endedAt = at ?? DateTimeOffset.UtcNow;
		AddSimulatedPhotos(endedAt);

		// Profile photos are copied with the party, like the real server keeps the uploaded ones.
		var players = _players.Select(p =>
		{
			if (p.Photo is not { } photo || !File.Exists(photo))
				return p;
			var copy = Path.Combine(Folder, $"avatar_{p.Id}{Path.GetExtension(photo)}");
			File.Copy(photo, copy, overwrite: true);
			return p with { Info = p.Info with { Photo = copy } };
		}).ToList();

		Parties.Add(new StoredParty(_partyId, _code!, _settings!, _start, endedAt, MyId!, players, _submissions.ToList(), []));
		Save();
		SaveRunning(null);
		PartyEnded?.Invoke();
		return true;
	}

	// The running party is saved after every change, so it survives the app being closed.
	private void SaveRunningParty()
	{
		if (_start is null || _ended)
			return;
		SaveRunning(new RunningStored(_partyId!, _code!, _settings!, _start, MyId!, _isHost, _players.ToList(), _submissions.ToList()));
	}

	// Leaves whatever party this phone was in, also the saved one.
	private void Reset()
	{
		SaveRunning(null);
		_simulation?.Cancel();
		_simulation = null;
		_autoEnd?.Cancel();
		_autoEnd = null;
		_players.Clear();
		_suggestions.Clear();
		_settings = null;
		_partyId = null;
		_code = null;
		_start = null;
		_ended = false;
		_submissions.Clear();
		_isHost = false;
		MyId = null;
	}

	private void CheckHost()
	{
		if (_code is null || !_isHost)
			throw new PartyException("Only the host can do this");
	}

	private static void CheckPlayer(PlayerInfo me)
	{
		var length = Profile.VisibleLength(me.Name);
		if (me.Name != "" && (length < Profile.MinNameLength || length > Profile.MaxNameLength))
			throw new PartyException($"Use {Profile.MinNameLength} to {Profile.MaxNameLength} characters for the name");
		if (me.Parties < 0)
			throw new PartyException("Invalid parties count");
	}

	private static string NewId() => Guid.NewGuid().ToString("N");

	[GeneratedRegex(@"^\d{5}$")]
	private static partial Regex CodePattern();
}
