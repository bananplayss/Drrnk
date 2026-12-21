namespace Drrnk.Server;

// What one player did in the party, for the titles. "ReachedAt" times break ties: whoever got there first wins.
public record PlayerStats(
	string PlayerId,
	int Photos,
	int QuestsDone,
	DateTimeOffset? FirstPhoto,
	DateTimeOffset? LastPhoto,
	double? AverageSeconds,       // average time from a quest arriving to its photo being sent
	int VotesGiven,
	DateTimeOffset? VotesReachedAt);

// End-of-party titles for the players outside the top 3. Worked out by the server (the fake one for now).
public static class Titles
{
	public const string Paparazzi = "Paparazzi – Most photos uploaded";
	public const string QuestMaster = "Quest Master – Most quests done";
	public const string EarlyBird = "Early Bird – First photo of the party";
	public const string SpeedDemon = "Speed Demon – Fastest to finish quests";
	public const string Cheerleader = "Cheerleader – Gave the most votes";
	public const string NightOwl = "Night Owl – Last photo of the party";
	public const string PartyAnimal = "Party Animal";

	// Each player gets exactly one title. Titles go out in this order, each to the best player who has none yet;
	// a player who can't earn any (for example no photos) is a Party Animal.
	public static Dictionary<string, string> Assign(IReadOnlyList<PlayerStats> players)
	{
		var titles = new Dictionary<string, string>();

		void Give(string title, IEnumerable<PlayerStats> ranked)
		{
			var best = ranked.FirstOrDefault(p => !titles.ContainsKey(p.PlayerId));
			if (best is not null)
				titles[best.PlayerId] = title;
		}

		var withPhotos = players.Where(p => p.Photos > 0).ToList();
		// Counts tie-break on who reached the count first, i.e. whose last photo came earlier.
		Give(Paparazzi, withPhotos.OrderByDescending(p => p.Photos).ThenBy(p => p.LastPhoto));
		Give(QuestMaster, withPhotos.OrderByDescending(p => p.QuestsDone).ThenBy(p => p.LastPhoto));
		Give(EarlyBird, withPhotos.OrderBy(p => p.FirstPhoto));
		Give(SpeedDemon, withPhotos.OrderBy(p => p.AverageSeconds).ThenBy(p => p.FirstPhoto));
		Give(Cheerleader, players.Where(p => p.VotesGiven > 0).OrderByDescending(p => p.VotesGiven).ThenBy(p => p.VotesReachedAt));
		Give(NightOwl, withPhotos.OrderByDescending(p => p.LastPhoto));

		foreach (var p in players)
			titles.TryAdd(p.PlayerId, PartyAnimal);
		return titles;
	}
}
