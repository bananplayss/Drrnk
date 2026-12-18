namespace Drrnk;

public enum QuestInterval { Low, Medium, High }

// Mockup only: the host's party settings, kept in memory while the app runs. Only the host changes them.
public static class MockParty
{
	public static QuestInterval Interval { get; set; } = QuestInterval.Medium;

	// When on, players see "Suggest quest" in the lobby.
	public static bool AllowSuggestions { get; set; } = true;

	// About how often a new quest arrives: Low 60, Medium 35, High 20 minutes.
	public static int Minutes(QuestInterval interval) => interval switch
	{
		QuestInterval.Low => 60,
		QuestInterval.High => 20,
		_ => 35,
	};
}
