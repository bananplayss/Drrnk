namespace Drrnk.Server;

// Everything the app asks of the party server. Shaped like the real server (REST calls plus SignalR events),
// so FakePartyService can be swapped for the real one later without changing the pages.
// Events are raised on the main thread.
public interface IPartyService
{
	// The party this phone is in, or null.
	PartyState? Current { get; }

	// This phone's player id in the current party.
	string? MyId { get; }

	// Host only: suggestions waiting for review.
	IReadOnlyList<QuestSuggestion> Suggestions { get; }

	Task<PartyState> CreatePartyAsync(PartySettings settings, PlayerInfo me);

	// Returns null when no party has this code.
	Task<PartyState?> JoinPartyAsync(string code, PlayerInfo me);

	Task LeavePartyAsync();

	Task UpdateProfileAsync(PlayerInfo me);

	// Players only, in the lobby, when the host allows suggestions.
	Task SendSuggestionAsync(string text);

	// Host only. The page saves an accepted quest to the host's custom quests; the server just removes it from the list.
	Task RemoveSuggestionAsync(string id);

	// Host only. customQuests: the host's custom quests when the party uses them, otherwise empty.
	// The server shares them in PartyState.Start, with the start time and the seed.
	Task StartPartyAsync(IReadOnlyList<string> customQuests);

	// Sends a quest photo. questTime: when the quest arrived (for the Speed Demon title).
	// The caller deletes the phone's copy once this succeeds.
	Task SubmitPhotoAsync(string quest, DateTimeOffset questTime, string photoPath);

	// Host only.
	Task EndPartyAsync();

	// After the party ends. Refused for players who left early.
	Task<PartyResults> GetResultsAsync();

	// Like (true) or take back the like (false) on a photo. One vote per photo; own photos allowed.
	Task VoteAsync(string photoId, bool vote);

	// Someone joined, left or changed their profile.
	event Action? PlayersChanged;

	// Host only: a suggestion arrived or was removed.
	event Action? SuggestionsChanged;

	event Action? PartyStarted;

	event Action? PartyEnded;

	// Someone voted or took a vote back: get the results again.
	event Action? ResultsChanged;
}

// The one party service the app uses. For now it's the fake, in-app server.
public static class Backend
{
	public static IPartyService Party { get; } = new FakePartyService();
}

// The server refused a call. The message can be shown to the user.
public class PartyException(string message) : Exception(message);
