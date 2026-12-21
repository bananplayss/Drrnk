namespace Drrnk.Pages;

// One pack in the shop. Packs are one-time, permanent unlocks on the buyer's account.
public record ShopPack(string Name, string Icon, string Price, string[] Includes);

public partial class ShopPage : ContentPage
{
	// Prices are placeholders from the mockup. Unlimited players is free for everyone, so it is not a pack.
	private static readonly ShopPack[] AllPacks =
	[
		new("VIP Pack", "icon_pack_crown.png", "$4.99",
		[
			"All paid party presets: Wild and every future preset",
		]),
		new("Party Log", "icon_pack_log.png", "$4.99",
		[
			"Keep the party history and photos for 7 days instead of 8 hours",
			"Save the party photos to your phone",
		]),
		new("All-in + Custom Slots", "icon_pack_dice.png", "$4.99",
		[
			"Everything in VIP Pack and Party Log",
			"Custom quests: write your own quests for your parties",
			"Your custom quests cover everyone in your party",
		]),
	];

	public ShopPage()
	{
		InitializeComponent();
		PackList.ItemsSource = AllPacks;
#if DEBUG
		var owned = Drrnk.Packs.Owned;
		DebugVip.IsToggled = owned.Vip;
		DebugLog.IsToggled = owned.Log;
		DebugAllIn.IsToggled = owned.AllIn;
		DebugPanel.IsVisible = true;
#endif
	}

	// Debug builds only: the switches are saved and apply to locks and lobby icons right away.
	private void OnDebugToggled(object? sender, ToggledEventArgs e)
	{
#if DEBUG
		Drrnk.Packs.SetDebugOwned(new Server.OwnedPacks(DebugVip.IsToggled, DebugLog.IsToggled, DebugAllIn.IsToggled));
#endif
	}

	private void OnPackTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not ShopPack pack)
			return;

		DetailsIcon.Source = pack.Icon;
		DetailsName.Text = pack.Name;
		BindableLayout.SetItemsSource(DetailsIncludes, pack.Includes);
		// No payment code in the mockup (Google Play Billing is out of scope until approved).
		DetailsBuy.Text = $"Buy {pack.Price} · coming soon";
		DetailsOverlay.IsVisible = true;
	}

	private void OnCloseDetailsTapped(object? sender, TappedEventArgs e) => DetailsOverlay.IsVisible = false;

	protected override bool OnBackButtonPressed()
	{
		// Android back closes the sheet first, then leaves the shop.
		if (DetailsOverlay.IsVisible)
		{
			DetailsOverlay.IsVisible = false;
			return true;
		}
		return base.OnBackButtonPressed();
	}

	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
