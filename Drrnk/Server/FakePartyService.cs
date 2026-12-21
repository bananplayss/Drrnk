using System.Text.RegularExpressions;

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
	private string? _code;
	private PartyStart? _start;
	private bool _ended;
	private bool _isHost;
	private CancellationTokenSource? _simulation;

	public PartyState? Current => _code is null || _settings is null
		? null
		: new PartyState(_code, _settings, _players.ToList(), _start);

	public string? MyId { get; private set; }

	public IReadOnlyList<QuestSuggestion> Suggestions => _suggestions.ToList();

	public event Action? PlayersChanged;
	public event Action? SuggestionsChanged;
	public event Action? PartyStarted;
	public event Action? PartyEnded;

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

	public async Task SubmitPhotoAsync(string quest, string photoPath)
	{
		await Task.Delay(NetworkDelay);
		if (_code is null || _start is null || _ended)
			throw new PartyException("The party isn't running");
		if (string.IsNullOrWhiteSpace(quest))
			throw new PartyException("Missing quest");
		if (!File.Exists(photoPath) || Path.GetExtension(photoPath) != ".jpg")
			throw new PartyException("A quest needs a photo");

		// "Upload": the fake server keeps its copy in its own folder, like files on the real server's disk.
		var folder = Path.Combine(FileSystem.AppDataDirectory, "fake_server", _code);
		Directory.CreateDirectory(folder);
		File.Copy(photoPath, Path.Combine(folder, $"{Guid.NewGuid():N}.jpg"));
	}

	public async Task EndPartyAsync()
	{
		await Task.Delay(NetworkDelay);
		CheckHost();
		_simulation?.Cancel();
		_ended = true;
		PartyEnded?.Invoke();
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
	private void StartNow(IReadOnlyList<string> customQuests)
	{
		_start = new PartyStart(DateTimeOffset.UtcNow, Random.Shared.Next(), customQuests);
		_suggestions.Clear(); // suggestions are lobby-only
		PartyStarted?.Invoke();
	}

	private void Reset()
	{
		_simulation?.Cancel();
		_simulation = null;
		_players.Clear();
		_suggestions.Clear();
		_settings = null;
		_code = null;
		_start = null;
		_ended = false;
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
