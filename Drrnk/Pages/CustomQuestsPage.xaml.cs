namespace Drrnk.Pages;

public partial class CustomQuestsPage : ContentPage
{
	public CustomQuestsPage()
	{
		InitializeComponent();
		BindableLayout.SetItemsSource(QuestList, MockQuests.CustomQuests);
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		Refresh();
	}

	private void Refresh()
	{
		var count = MockQuests.CustomQuests.Count;
		CountLabel.Text = $"{count} / {MockQuests.MaxCustomQuests}";
		var full = count >= MockQuests.MaxCustomQuests;
		AddButton.Opacity = full ? 0.4 : 1;
	}

	private void OnNewQuestChanged(object? sender, TextChangedEventArgs e) => AddError.IsVisible = false;

	private void OnAddTapped(object? sender, TappedEventArgs e)
	{
		if (MockQuests.CustomQuests.Count >= MockQuests.MaxCustomQuests)
		{
			ShowError($"You can have up to {MockQuests.MaxCustomQuests} quests");
			return;
		}

		var text = (NewQuestEditor.Text ?? "").Trim();
		if (MockQuests.Validate(text) is { } error)
		{
			ShowError(error);
			return;
		}

		MockQuests.CustomQuests.Insert(0, text);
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
		if (e.Parameter is string quest)
			MockQuests.CustomQuests.Remove(quest);
		Refresh();
	}

	private async void OnSeePackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("shop");

	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
