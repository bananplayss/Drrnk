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
		var window = new Window(new AppShell());
		window.Stopped += (_, _) => InBackground = true;
		window.Resumed += (_, _) => InBackground = false;
		window.Activated += (_, _) => InBackground = false;
		return window;
	}

	// The app isn't on screen. Used to decide whether "the party is over" needs a notification.
	public static bool InBackground { get; private set; }
}