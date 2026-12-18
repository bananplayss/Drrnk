using System.Globalization;

namespace Drrnk;

// Mockup only: the player's name and photo, kept in memory while the app runs.
// Real saving (Preferences for the name, a file in app storage for the photo) comes in the prototype phase.
public static class MockProfile
{
	public const int MinNameLength = 2;
	public const int MaxNameLength = 16;

	public static string Name { get; set; } = "";

	// Null means no photo: an initial is shown instead. The photo is optional.
	public static string? Photo { get; set; }

	// The player confirmed being 18 or older (in memory only for the mockup).
	public static bool AgeConfirmed { get; set; }

	// How many parties this player has taken part in. Goes up when a party they are in starts.
	// Stored on the phone in the prototype (Preferences), like the name.
	public static int Parties { get; set; }

	public static string PartiesText(int count) => count == 1 ? "1 party" : $"{count} parties";

	// Counts what the user sees as characters, so an emoji counts as one.
	public static int VisibleLength(string text) => new StringInfo(text).LengthInTextElements;

	public static string Initial(string name) =>
		string.IsNullOrWhiteSpace(name) ? "?" : StringInfo.GetNextTextElement(name.Trim()).ToUpperInvariant();
}
