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

	// Returns to a running party after the app was closed: the party this player is in, or null if it ended
	// (its results may still be open) or doesn't exist.
	Task<PartyState?> ReconnectAsync(string partyId, string myId);

	// Host only. The party also ends by itself PartyLimits.AutoEnd (24 hours) after it starts.
	Task EndPartyAsync();

	// A finished party's results. Refused for players who left early, and once the party is gone from their log.
	Task<PartyResults> GetResultsAsync(string partyId);

	// Like (true) or take back the like (false) on a photo. One vote per photo; own photos allowed.
	// Open for the first 8 hours after the party ends.
	Task VoteAsync(string partyId, string photoId, bool vote);

	// Deletes one of your own photos for everyone, with its votes. Only while voting is open; nobody else can delete it.
	Task DeletePhotoAsync(string partyId, string photoId);

	// Hides someone else's photo for you only (hide = false shows it again). Others still see it; its votes still count.
	Task HidePhotoAsync(string partyId, string photoId, bool hide);

	// Reports someone else's photo and hides it for you. Reports never remove a photo.
	Task ReportPhotoAsync(string partyId, string photoId, ReportReason reason);

	// This player's finished parties, newest first: for 8 hours after each ends, or 30 days with Party Log.
	Task<IReadOnlyList<PartyLogEntry>> GetPartyLogAsync();

	// Someone joined, left or changed their profile.
	event Action? PlayersChanged;

	// Host only: a suggestion arrived or was removed.
	event Action? SuggestionsChanged;

	event Action? PartyStarted;

	// The host ended the party, or 24 hours passed.
	event Action? PartyEnded;

	// Someone voted, took a vote back or deleted their photo: get the results again.
	event Action? ResultsChanged;
}

// The one party service the app uses. For now it's the fake, in-app server.
public static class Backend
{
	public static IPartyService Party { get; } = new FakePartyService();
}

// The server refused a call. The message can be shown to the user.
public class PartyException(string message) : Exception(message);
