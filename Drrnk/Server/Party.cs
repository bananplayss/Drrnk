namespace Drrnk.Server;

public enum QuestInterval
{
	Low,
	Medium,
	High,
#if DEBUG
	// Debug builds only: a quest about every minute, for testing.
	Test,
#endif
}

public enum Preset { Normal, Friendly, Wild, Custom }

// The host's choices for a party. They're sent with CreateParty and can't change once the party exists.
public record PartySettings(Preset Preset, QuestInterval Interval, bool AllowSuggestions, bool UseCustomQuests)
{
	// How long until the next quest, in seconds: slightly random, from the party's seed, so it's the same on every phone.
	// Low about every 60 minutes (50 to 70), Medium 35 (30 to 40), High 20 (17 to 23).
	public static (int Min, int Max) GapSeconds(QuestInterval interval) => interval switch
	{
		QuestInterval.Low => (50 * 60, 70 * 60),
		QuestInterval.High => (17 * 60, 23 * 60),
#if DEBUG
		QuestInterval.Test => (50, 70),
#endif
		_ => (30 * 60, 40 * 60),
	};

	public static string Describe(QuestInterval interval) => interval switch
	{
		QuestInterval.Low => "A new quest about every 60 minutes (50 to 70).",
		QuestInterval.High => "A new quest about every 20 minutes (17 to 23).",
#if DEBUG
		QuestInterval.Test => "Debug: a new quest about every minute.",
#endif
		_ => "A new quest about every 35 minutes (30 to 40).",
	};
}

// Which packs a player owns. All-in includes the other two.
public record OwnedPacks(bool Vip, bool Log, bool AllIn)
{
	public bool HasPaidPresets => Vip || AllIn;
	public bool HasCustomQuests => AllIn;
}

// What a player sends about themselves when they create or join a party, or change their profile.
// The name may be empty (the host doesn't need one); otherwise 2 to 16 characters.
public record PlayerInfo(string Name, string? Photo, int Parties, OwnedPacks Packs);

// A player as everyone in the party sees them.
// Icons: gear = host; dice = All-in (it includes the other two, so only the dice shows); crown = VIP Pack; book = Party Log.
public record PartyPlayer(string Id, PlayerInfo Info, bool IsHost)
{
	public string Name => Info.Name != "" ? Info.Name : IsHost ? "Host" : "Player";
	public string? Photo => Info.Photo;
	public bool HasPhoto => Info.Photo is not null;
	public string Initial => Profile.Initial(Name);
	public string PartiesText => Profile.PartiesText(Info.Parties);
	public bool AllIn => Info.Packs.AllIn;
	public bool ShowVip => Info.Packs.Vip && !AllIn;
	public bool ShowLog => Info.Packs.Log && !AllIn;
}

// A quest a player suggested to the host from the lobby. Only the host sees suggestions; there are none once the party starts.
public record QuestSuggestion(string Id, string Player, string? Avatar, string Text)
{
	public string Initial => Profile.Initial(Player);
	public bool HasAvatar => Avatar is not null;
}

// What the server sends to everyone when the party starts. Each phone works out the quest times and its own quests
// from it (Quests/QuestSchedule.cs), so it needs no network during the party.
// CustomQuests: the host's custom quests when "Use custom quests" is on (players' phones pick from them too), otherwise empty.
public record PartyStart(DateTimeOffset Time, int Seed, IReadOnlyList<string> CustomQuests);

// The party as the server shares it with everyone in it. Start is null until the party starts.
// Id stays the same forever (the Party Log uses it); the 5-digit code is only for joining.
public record PartyState(string Id, string Code, PartySettings Settings, IReadOnlyList<PartyPlayer> Players, PartyStart? Start)
{
	public bool Started => Start is not null;
}

// The host's choices on Party setup and Party settings before the party is created (kept in memory).
public static class NextParty
{
	public static QuestInterval Interval { get; set; } = QuestInterval.Medium;

	// When on, players see "Suggest quest" in the lobby. Needs All-in (accepted suggestions become custom quests),
	// so without it the party is created with suggestions off.
	public static bool AllowSuggestions { get; set; } = true;
}

// --- After the party: voting and results ---

// One photo in the results feed. VotedByMe: this phone's player liked it. Mine: this phone's player sent it.
// HiddenByMe: this phone's player hid or reported it (only they stop seeing it).
public record ResultPhoto(string Id, string PlayerId, string Quest, string Photo, DateTimeOffset Time, int Votes, bool VotedByMe,
	bool Mine, bool HiddenByMe);

// Why a player reports a photo. A fixed list, so the server stores no free text.
public enum ReportReason
{
	Sexual,
	Violence,
	Harassment,
	Other,
}

public static class ReportReasons
{
	public static string Describe(ReportReason reason) => reason switch
	{
		ReportReason.Sexual => "Nudity or sexual",
		ReportReason.Violence => "Violence or danger",
		ReportReason.Harassment => "Harassment or hate",
		_ => "Other",
	};
}

// A player in the results. Place is 1 to 3 for the top 3 (by total votes on their photos), otherwise 0 and a title.
public record ResultPlayer(PartyPlayer Player, int Votes, int Place, string? Title);

// The results as the server shares them. They change live with every vote.
// VisibleUntil: when the party disappears for this player (8 hours after the end, or 30 days with Party Log).
// Voting is open for the first 8 hours, while the party exists for everyone.
public record PartyResults(IReadOnlyList<ResultPhoto> Photos, IReadOnlyList<ResultPlayer> Players,
	DateTimeOffset EndedAt, DateTimeOffset VisibleUntil, bool VotingOpen)
{
	public bool InMyLog => VisibleUntil > EndedAt + PartyLimits.FreeLog;
}

// One finished party in this player's Party Log.
public record PartyLogEntry(string Id, DateTimeOffset StartedAt, DateTimeOffset EndedAt, int Players, int Photos, DateTimeOffset VisibleUntil);

// How long things last. Debug builds have a switch in the Shop that makes them short, for testing.
public static class PartyLimits
{
	// A party ends by itself this long after it starts.
	public static TimeSpan AutoEnd => Short ? TimeSpan.FromMinutes(3) : TimeSpan.FromHours(24);

	// After the end, every player who stayed can see the party (and vote) this long; then it's deleted.
	public static TimeSpan FreeLog => Short ? TimeSpan.FromMinutes(5) : TimeSpan.FromHours(8);

	// Party Log owners keep it in their log this long after the end.
	public static TimeSpan PaidLog => Short ? TimeSpan.FromMinutes(15) : TimeSpan.FromDays(30);

	// "8 hours", "30 days", "5 minutes": for texts that state a rule.
	public static string Describe(TimeSpan length) =>
		length.TotalDays >= 2 ? $"{length.TotalDays:0} days"
		: length.TotalHours >= 2 ? $"{length.TotalHours:0} hours"
		: $"{length.TotalMinutes:0} minutes";

	// "in 5 h", "in 29 days", "in 3 min": for how long is left.
	public static string Left(DateTimeOffset until)
	{
		var left = until - DateTimeOffset.UtcNow;
		if (left <= TimeSpan.Zero)
			return "now";
		return left.TotalDays >= 2 ? $"in {(int)left.TotalDays} days"
			: left.TotalHours >= 1 ? $"in {(int)left.TotalHours} h"
			: $"in {Math.Max(1, (int)Math.Ceiling(left.TotalMinutes))} min";
	}

#if DEBUG
	private const string ShortKey = "debug_short_limits";

	public static bool Short
	{
		get => Preferences.Default.Get(ShortKey, false);
		set => Preferences.Default.Set(ShortKey, value);
	}
#else
	public static bool Short => false;
#endif
}
