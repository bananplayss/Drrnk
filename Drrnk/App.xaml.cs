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
		// The first page (AgeGatePage) decides where the app opens: back into a running party, or Home.
		var window = new Window(new AppShell());
		window.Stopped += (_, _) => InBackground = true;
		window.Resumed += (_, _) => InBackground = false;
		window.Activated += (_, _) => InBackground = false;
		return window;
	}

	// The app isn't on screen. Used to decide whether "the party is over" needs a notification.
	public static bool InBackground { get; private set; }
}