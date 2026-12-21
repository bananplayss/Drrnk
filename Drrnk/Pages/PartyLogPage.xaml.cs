using Drrnk.Server;

namespace Drrnk.Pages;

// One party in the list.
public record LogRow(string Id, string Date, string Counts, string Gone);

public partial class PartyLogPage : ContentPage
{
	private bool _busy;

	public PartyLogPage()
	{
		InitializeComponent();
	}

	// Loaded each time: parties disappear as their time runs out, and packs can change in the Shop.
	protected override async void OnAppearing()
	{
		base.OnAppearing();
		var ownsLog = Packs.Owned.Log || Packs.Owned.AllIn;
		InfoLabel.Text = ownsLog
			? $"You own Party Log: your parties stay here for {PartyLimits.Describe(PartyLimits.PaidLog)}."
			: $"Parties stay here for {PartyLimits.Describe(PartyLimits.FreeLog)} after they end. " +
			  $"With Party Log, for {PartyLimits.Describe(PartyLimits.PaidLog)}.";
		try
		{
			var parties = await Backend.Party.GetPartyLogAsync();
			var rows = parties.Select(p => new LogRow(
				p.Id,
				p.StartedAt.ToLocalTime().ToString("MMM d, HH:mm"),
				$"{p.Players} players · {(p.Photos == 1 ? "1 photo" : $"{p.Photos} photos")}",
				$"Disappears {PartyLimits.Left(p.VisibleUntil)}")).ToList();
			BindableLayout.SetItemsSource(List, rows);
			EmptyLabel.IsVisible = rows.Count == 0;
		}
		catch (PartyException ex)
		{
			await DisplayAlertAsync("Couldn't load the Party Log", ex.Message, "OK");
		}
	}

	private async void OnPartyTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not string id || _busy)
			return;
		_busy = true;
		await Shell.Current.GoToAsync("results", new Dictionary<string, object> { ["party"] = id, ["from"] = "log" });
		_busy = false;
	}

	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
