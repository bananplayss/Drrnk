using System.Text.Json;

namespace Drrnk.Server;

// Prototype only: where the fake server keeps finished parties, so the Party Log survives an app restart.
// One JSON file in the fake server's folder on the phone. Not a database: the real server keeps parties in its
// own SQLite database. Photos stay in each party's folder (fake_server/<party id>/).
public static class FakeStore
{
	// A sent quest photo.
	public record Submission(string Id, string PlayerId, string Quest, string Photo, DateTimeOffset QuestTime, DateTimeOffset Time);

	// A report on a photo. Kept for the developer to review on the real server (Phase 3).
	public record Report(string PhotoId, string ReporterId, ReportReason Reason, DateTimeOffset Time);

	// A finished party as seen by this phone's player (MyId). Votes: photo id → (voter id → when they voted).
	// Hidden: player id → the photos they hid or reported. Both start empty for parties saved before P7.
	public record StoredParty(
		string Id,
		string Code,
		PartySettings Settings,
		PartyStart Start,
		DateTimeOffset EndedAt,
		string MyId,
		List<PartyPlayer> Players,
		List<Submission> Submissions,
		Dictionary<string, Dictionary<string, DateTimeOffset>> Votes)
	{
		// The server keeps the party 8 hours after it ends, or 30 days if someone in it owns Party Log.
		public DateTimeOffset KeptUntil => EndedAt +
			(Players.Any(p => p.Info.Packs.Log || p.Info.Packs.AllIn) ? PartyLimits.PaidLog : PartyLimits.FreeLog);

		// For this player: 8 hours like everyone, or 30 days if they own Party Log (and the party is kept).
		public DateTimeOffset VisibleUntil(OwnedPacks mine) =>
			mine.Log || mine.AllIn ? KeptUntil : EndedAt + PartyLimits.FreeLog;

		public bool VotingOpen => DateTimeOffset.UtcNow < EndedAt + PartyLimits.FreeLog;

		public Dictionary<string, HashSet<string>> Hidden { get; init; } = [];

		public List<Report> Reports { get; init; } = [];

		public bool IsHiddenBy(string playerId, string photoId) =>
			Hidden.TryGetValue(playerId, out var hidden) && hidden.Contains(photoId);
	}

	public static string Root => Path.Combine(FileSystem.AppDataDirectory, "fake_server");

	private static string FilePath => Path.Combine(Root, "parties.json");

	private static List<StoredParty>? _parties;

	public static List<StoredParty> Parties => _parties ??= Load();

	private static List<StoredParty> Load()
	{
		try
		{
			if (File.Exists(FilePath))
				return JsonSerializer.Deserialize<List<StoredParty>>(File.ReadAllText(FilePath)) ?? [];
		}
		catch (Exception)
		{
			// Unreadable file: start empty rather than crash (prototype data only).
		}
		return [];
	}

	public static void Save()
	{
		Directory.CreateDirectory(Root);
		File.WriteAllText(FilePath, JsonSerializer.Serialize(Parties));
	}

	public static string FolderOf(string partyId)
	{
		var folder = Path.Combine(Root, partyId);
		Directory.CreateDirectory(folder);
		return folder;
	}

	// The cleanup job: deletes parties (and their photos) the server no longer keeps.
	public static void Cleanup()
	{
		var now = DateTimeOffset.UtcNow;
		var gone = Parties.Where(p => p.KeptUntil <= now).ToList();
		if (gone.Count == 0)
			return;
		foreach (var party in gone)
		{
			Parties.Remove(party);
			var folder = Path.Combine(Root, party.Id);
			if (Directory.Exists(folder))
				Directory.Delete(folder, recursive: true);
		}
		Save();
	}
}
