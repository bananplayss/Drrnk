using System.Text.Json;

namespace Drrnk;

// What this phone remembers about the party it's playing, so it can return to it after Android closed the app
// (swiped away, or closed when an "Only this time" permission ran out). Saved with Preferences, only while a party runs.
// Skipped: the player used their skip. DoneNumber: the last quest number they sent a photo for (-1: none).
public record RunningPartyInfo(string PartyId, string MyId, bool Skipped, int DoneNumber, string? LastQuest);

public static class RunningParty
{
	private const string Key = "running_party";

	public static RunningPartyInfo? Get()
	{
		var json = Preferences.Default.Get(Key, "");
		if (json == "")
			return null;
		try
		{
			return JsonSerializer.Deserialize<RunningPartyInfo>(json);
		}
		catch (JsonException)
		{
			Clear();
			return null;
		}
	}

	public static void Save(RunningPartyInfo info) => Preferences.Default.Set(Key, JsonSerializer.Serialize(info));

	public static void Clear() => Preferences.Default.Remove(Key);
}
