using System.Globalization;
using Drrnk.Server;

namespace Drrnk;

// The player's own data, kept only on this phone. Name, 18+ answer and parties count are saved with Preferences.
public static class Profile
{
	public const int MinNameLength = 2;
	public const int MaxNameLength = 16;

	private const string NameKey = "profile_name";
	private const string AgeConfirmedKey = "age_confirmed";
	private const string PartiesKey = "parties";

	public static string Name
	{
		get => Preferences.Default.Get(NameKey, "");
		set => Preferences.Default.Set(NameKey, value);
	}

	// The profile photo is a file in the app's own folder. Preferences keep only its file name,
	// which changes with every new photo so an old copy is never shown from cache.
	private const string PhotoKey = "profile_photo";

	// Full path of the photo, or null for no photo: an initial is shown instead. The photo is optional.
	public static string? Photo
	{
		get
		{
			var name = Preferences.Default.Get(PhotoKey, "");
			if (name == "")
				return null;
			var path = Path.Combine(FileSystem.AppDataDirectory, name);
			return File.Exists(path) ? path : null;
		}
	}

	// Saves a newly taken photo (moved out of the temporary folder), or removes the photo when null.
	public static void SetPhoto(string? newPhoto)
	{
		if (newPhoto == Photo)
			return;

		var old = Photo;
		if (newPhoto is null)
		{
			Preferences.Default.Remove(PhotoKey);
		}
		else
		{
			var name = $"profile_{Guid.NewGuid():N}.jpg";
			File.Move(newPhoto, Path.Combine(FileSystem.AppDataDirectory, name));
			Preferences.Default.Set(PhotoKey, name);
		}
		Camera.Delete(old);
	}

	// The player confirmed being 18 or older.
	public static bool AgeConfirmed
	{
		get => Preferences.Default.Get(AgeConfirmedKey, false);
		set => Preferences.Default.Set(AgeConfirmedKey, value);
	}

	// How many parties this player has taken part in. Goes up when a party they are in starts.
	public static int Parties
	{
		get => Preferences.Default.Get(PartiesKey, 0);
		set => Preferences.Default.Set(PartiesKey, value);
	}

	// What this phone sends to the party server about its player.
	public static PlayerInfo Info => new(Name, Photo, Parties, Packs.Owned);

	public static string PartiesText(int count) => count == 1 ? "1 party" : $"{count} parties";

	// Counts what the user sees as characters, so an emoji counts as one.
	public static int VisibleLength(string text) => new StringInfo(text).LengthInTextElements;

	public static string Initial(string name) =>
		string.IsNullOrWhiteSpace(name) ? "?" : StringInfo.GetNextTextElement(name.Trim()).ToUpperInvariant();
}
