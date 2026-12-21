namespace Drrnk;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		Routing.RegisterRoute("join", typeof(Pages.JoinPage));
		Routing.RegisterRoute("setup", typeof(Pages.PartySetupPage));
		Routing.RegisterRoute("lobby", typeof(Pages.LobbyPage));
		Routing.RegisterRoute("quest", typeof(Pages.ActiveQuestPage));
		Routing.RegisterRoute("results", typeof(Pages.ResultsPage));
		Routing.RegisterRoute("shop", typeof(Pages.ShopPage));
		Routing.RegisterRoute("profile", typeof(Pages.ProfilePage));
		Routing.RegisterRoute("customquests", typeof(Pages.CustomQuestsPage));
		Routing.RegisterRoute("partysettings", typeof(Pages.PartySettingsPage));
		Routing.RegisterRoute("partylog", typeof(Pages.PartyLogPage));
	}
}
