using System.Collections.ObjectModel;
using System.Text.Json;

namespace Drrnk;

// The host's custom quests, saved on the host's phone (Preferences, as a JSON list) for future parties.
// All of them are always used when custom quests are on.
public static class CustomQuests
{
	public const int MinTextLength = 5;
	public const int MaxTextLength = 120;
	public const int MaxCount = 150;

	private const string Key = "custom_quests";

	public static ObservableCollection<string> All { get; } = Load();

	private static ObservableCollection<string> Load()
	{
		List<string>? saved = null;
		try
		{
			saved = JsonSerializer.Deserialize<List<string>>(Preferences.Default.Get(Key, "[]"));
		}
		catch (JsonException)
		{
			// Unreadable saved data: start with an empty list rather than crash.
		}

		var list = new ObservableCollection<string>(saved ?? []);
		list.CollectionChanged += (_, _) => Preferences.Default.Set(Key, JsonSerializer.Serialize(list));
		return list;
	}

	// Quest text: 5 to 120 characters (emoji count as one).
	public static string? Validate(string text)
	{
		var length = Profile.VisibleLength(text.Trim());
		if (length == 0)
			return "Please write a quest";
		if (length < MinTextLength || length > MaxTextLength)
			return $"Use {MinTextLength} to {MaxTextLength} characters";
		return null;
	}
}
