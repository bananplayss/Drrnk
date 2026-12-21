using Drrnk.Quests;
using Drrnk.Server;

namespace Drrnk.Pages;

public partial class JoinPage : ContentPage
{
	public JoinPage()
	{
		InitializeComponent();
	}

	// The party code is 5 digits. The number keyboard can still offer "." or "-", so keep digits only.
	private void OnCodeTextChanged(object? sender, TextChangedEventArgs e)
	{
		var digits = new string((e.NewTextValue ?? "").Where(char.IsAsciiDigit).ToArray());
		if (digits != e.NewTextValue)
			CodeEntry.Text = digits;
		JoinError.IsVisible = false;
	}

	private bool _busy;

	// Joining is the first moment the app talks to the (fake) server.
	private async void OnJoinTapped(object? sender, TappedEventArgs e)
	{
		if (_busy)
			return;
		var code = CodeEntry.Text ?? "";
		if (code.Length != 5)
		{
			ShowError("The party code has 5 digits");
			return;
		}

		_busy = true;
		JoinButton.Opacity = 0.5;
		try
		{
			var party = await Backend.Party.JoinPartyAsync(code, Profile.Info);
			if (party is null)
			{
				ShowError("Party not found");
				return;
			}
			CodeEntry.Unfocus();
			await QuestNotifications.AskPermissionAsync();
			await Shell.Current.GoToAsync("lobby");
		}
		catch (PartyException ex)
		{
			ShowError(ex.Message);
		}
		finally
		{
			_busy = false;
			JoinButton.Opacity = 1;
		}
	}

	private void ShowError(string message)
	{
		JoinError.Text = message;
		JoinError.IsVisible = true;
	}

	private async void OnSettingTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("profile");

	private async void OnBackTapped(object? sender, TappedEventArgs e) =>
		await Shell.Current.GoToAsync("..");
}
