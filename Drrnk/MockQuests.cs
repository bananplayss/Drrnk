using System.Collections.ObjectModel;

namespace Drrnk;

// A quest a player suggested to the host from the lobby. Only the host sees suggestions; there are none once the party starts.
public record QuestSuggestion(string Player, string? Avatar, string Text)
{
	public string Initial => MockProfile.Initial(Player);
	public bool HasAvatar => Avatar is not null;
}

// Mockup only: custom quests and lobby suggestions, kept in memory while the app runs.
// Real saving of the host's custom quests (on the host's phone) comes in the prototype phase.
public static class MockQuests
{
	public const int MinTextLength = 5;
	public const int MaxTextLength = 120;
	public const int MaxCustomQuests = 150;

	// The host's custom quests. All of them are always used.
	public static ObservableCollection<string> CustomQuests { get; } =
	[
		"Give a 30-second speech about why the host is great.",
		"Teach someone a dance move and film the result.",
		"Get the whole party into one photo, everyone mid-jump.",
	];

	public static ObservableCollection<QuestSuggestion> Suggestions { get; } =
	[
		new("Olivia", "avatar_3.png", "Find two people with the same shoes and take a photo."),
		new("Liam", "avatar_2.png", "Recreate a famous movie scene with props from the room."),
	];

	// Quest text: 5 to 120 characters (emoji count as one).
	public static string? Validate(string text)
	{
		var length = MockProfile.VisibleLength(text.Trim());
		if (length == 0)
			return "Please write a quest";
		if (length < MinTextLength || length > MaxTextLength)
			return $"Use {MinTextLength} to {MaxTextLength} characters";
		return null;
	}
}
