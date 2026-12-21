using Microsoft.Extensions.DependencyInjection;

namespace Drrnk;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		// The prototype's party lives in memory, so when the app opens again after it was closed there's no party:
		// quest notifications left over from it are cancelled. (Reconnecting comes with the real server.)
		// Not in the constructor: a quest alarm also starts the app in the background, without a window,
		// and cancelling there would wipe the party's remaining notifications.
		Quests.QuestNotifications.CancelAll();
		return new Window(new AppShell());
	}
}