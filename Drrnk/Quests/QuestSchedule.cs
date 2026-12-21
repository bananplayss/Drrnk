using System.Text;
using Drrnk.Server;

namespace Drrnk.Quests;

// When quests arrive. Quest 0 arrives when the party starts; the gaps after it are slightly random,
// from the party's seed, so every phone in the party gets the same times without talking to the server.
public class QuestSchedule(DateTimeOffset start, QuestInterval interval, int seed)
{
	private readonly SeededRandom _random = new(SeededRandom.Mix((ulong)(uint)seed, 1));
	private readonly List<DateTimeOffset> _times = [start];
	private int _last;

	// When quest number n arrives.
	public DateTimeOffset TimeOf(int n)
	{
		var (min, max) = PartySettings.GapSeconds(interval);
		while (_times.Count <= n)
			_times.Add(_times[^1].AddSeconds(min + _random.Next(max - min + 1)));
		return _times[n];
	}

	// The number of the quest running at this moment (0 until the second quest arrives).
	public int NumberAt(DateTimeOffset now)
	{
		if (now < TimeOf(_last))
			_last = 0; // the clock went back; count again from the start
		while (TimeOf(_last + 1) <= now)
			_last++;
		return _last;
	}
}

// One player's own quests: the pool shuffled with the party's seed and the player's id, so each player gets a
// different order with no repeats. When the whole pool is used up, it starts over in a new order.
public class PlayerQuests(IReadOnlyList<string> pool, int seed, string playerId)
{
	private readonly List<string> _order = [];
	private readonly ulong _playerSeed = SeededRandom.Mix((ulong)(uint)seed, SeededRandom.Hash(playerId));

	// The player's k-th quest.
	public string Get(int k)
	{
		while (_order.Count <= k)
			AddRound(_order.Count / pool.Count);
		return _order[k];
	}

	private void AddRound(int round)
	{
		var random = new SeededRandom(SeededRandom.Mix(_playerSeed, (ulong)round));
		var shuffled = pool.ToList();
		for (var i = shuffled.Count - 1; i > 0; i--)
		{
			var j = random.Next(i + 1);
			(shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
		}
		// A new round never starts with the quest the last one ended with.
		if (shuffled.Count > 1 && _order.Count > 0 && shuffled[0] == _order[^1])
			(shuffled[0], shuffled[1]) = (shuffled[1], shuffled[0]);
		_order.AddRange(shuffled);
	}
}

// A small random number generator (SplitMix64). .NET's seeded Random may give different numbers in other
// .NET versions, but every phone (and later iOS and the server) must get exactly the same numbers from a seed.
public class SeededRandom(ulong seed)
{
	private ulong _state = seed;

	public ulong NextULong()
	{
		var z = _state += 0x9E3779B97F4A7C15;
		z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
		z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
		return z ^ (z >> 31);
	}

	// 0 to max - 1.
	public int Next(int max) => (int)(NextULong() % (ulong)max);

	// Combines two numbers into one seed.
	public static ulong Mix(ulong a, ulong b) => new SeededRandom(a ^ (b * 0x9E3779B97F4A7C15)).NextULong();

	// A hash of a text that's the same everywhere (string.GetHashCode changes every time the app starts). FNV-1a.
	public static ulong Hash(string text)
	{
		var hash = 14695981039346656037UL;
		foreach (var b in Encoding.UTF8.GetBytes(text))
			hash = (hash ^ b) * 1099511628211UL;
		return hash;
	}
}
