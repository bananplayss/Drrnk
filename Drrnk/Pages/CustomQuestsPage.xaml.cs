namespace Drrnk.Pages;

public partial class CustomQuestsPage : ContentPage
{
	public CustomQuestsPage()
	{
		InitializeComponent();
		BindableLayout.SetItemsSource(QuestList, MockQuests.CustomQuests);
		BindableLayout.SetItemsSource(SuggestionList, MockQuests.Suggestions);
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
		NoSuggestionsLabel.IsVisible = MockQuests.Suggestions.Count == 0;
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

	// The host decides: ✓ adds the suggestion to their quests, ✕ drops it.
	private void OnAcceptTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not QuestSuggestion suggestion)
			return;
		if (MockQuests.CustomQuests.Count >= MockQuests.MaxCustomQuests)
		{
			ShowError($"You can have up to {MockQuests.MaxCustomQuests} quests");
			return;
		}
		MockQuests.Suggestions.Remove(suggestion);
		MockQuests.CustomQuests.Insert(0, suggestion.Text);
		Refresh();
	}

	private void OnDeclineTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is QuestSuggestion suggestion)
			MockQuests.Suggestions.Remove(suggestion);
		Refresh();
	}

	private async void OnSeePackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("shop");

	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
