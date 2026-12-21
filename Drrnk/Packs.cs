using Drrnk.Server;

namespace Drrnk;

// The packs this player owns. Purchases (Google Play Billing) aren't built yet, so nothing is owned,
// except in Debug builds, where the Shop's "Debug: pretend to own" switches can turn packs on for testing.
public static class Packs
{
	public static OwnedPacks Owned =>
#if DEBUG
		new(Preferences.Default.Get(VipKey, false), Preferences.Default.Get(LogKey, false), Preferences.Default.Get(AllInKey, false));
#else
		new(false, false, false);
#endif

#if DEBUG
	private const string VipKey = "debug_own_vip";
	private const string LogKey = "debug_own_log";
	private const string AllInKey = "debug_own_allin";

	public static void SetDebugOwned(OwnedPacks packs)
	{
		Preferences.Default.Set(VipKey, packs.Vip);
		Preferences.Default.Set(LogKey, packs.Log);
		Preferences.Default.Set(AllInKey, packs.AllIn);
	}
#endif
}
