namespace Drrnk.Pages;

public partial class CustomQuestsPage : ContentPage
{
	public CustomQuestsPage()
	{
		InitializeComponent();
		BindableLayout.SetItemsSource(QuestList, CustomQuests.All);
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		// Custom quests need the All-in pack. Without it the list can be seen, but not changed.
		var locked = !Packs.Owned.HasCustomQuests;
		LockBanner.IsVisible = locked;
		NewQuestEditor.IsEnabled = !locked;
		QuestList.IsEnabled = !locked;
		QuestList.Opacity = locked ? 0.6 : 1;
		Refresh();
	}

	private void Refresh()
	{
		var count = CustomQuests.All.Count;
		CountLabel.Text = $"{count} / {CustomQuests.MaxCount}";
		var full = count >= CustomQuests.MaxCount;
		AddButton.Opacity = full || !Packs.Owned.HasCustomQuests ? 0.4 : 1;
	}

	private void OnNewQuestChanged(object? sender, TextChangedEventArgs e) => AddError.IsVisible = false;

	private async void OnAddTapped(object? sender, TappedEventArgs e)
	{
		if (!Packs.Owned.HasCustomQuests)
		{
			await Shell.Current.GoToAsync("shop");
			return;
		}
		if (CustomQuests.All.Count >= CustomQuests.MaxCount)
		{
			ShowError($"You can have up to {CustomQuests.MaxCount} quests");
			return;
		}

		var text = (NewQuestEditor.Text ?? "").Trim();
		if (CustomQuests.Validate(text) is { } error)
		{
			ShowError(error);
			return;
		}

		CustomQuests.All.Insert(0, text);
		NewQuestEditor.Text = "";
		NewQuestEditor.Unfocus();
		Refresh();
	}

	private void ShowError(string message)
	{
		AddError.Text = message;
		AddError.IsVisible = true;
	}

	private void OnDeleteTapped(object? sender, TappedEventArgs e)
	{
		if (!Packs.Owned.HasCustomQuests)
			return;
		if (e.Parameter is string quest)
			CustomQuests.All.Remove(quest);
		Refresh();
	}

	private async void OnSeePackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("shop");

	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
