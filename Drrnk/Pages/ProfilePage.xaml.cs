namespace Drrnk.Pages;

public partial class ProfilePage : ContentPage
{
	// Mockup stand-ins for taken photos: each "take photo" uses the next sample avatar.
	private static readonly string[] SamplePhotos = ["avatar_1.png", "avatar_2.png", "avatar_3.png"];
	private int _nextSample;

	private string? _photo;

	public ProfilePage()
	{
		InitializeComponent();
		NameEntry.Text = MockProfile.Name;
		_photo = MockProfile.Photo;
		ShowPhoto();
	}

	// Camera only (no gallery). The mockup has no camera access yet.
	private void OnTakePhotoTapped(object? sender, TappedEventArgs e)
	{
		_photo = SamplePhotos[_nextSample++ % SamplePhotos.Length];
		ShowPhoto();
	}

	private void OnRemovePhotoTapped(object? sender, TappedEventArgs e)
	{
		_photo = null;
		ShowPhoto();
	}

	private void ShowPhoto()
	{
		var hasPhoto = _photo is not null;
		PhotoImage.Source = _photo;
		PhotoImage.IsVisible = hasPhoto;
		RemovePhotoButton.IsVisible = hasPhoto;
		InitialLabel.Text = MockProfile.Initial(NameEntry.Text ?? "");
		TakePhotoLabel.Text = hasPhoto ? "Retake photo" : "Take photo";
	}

	private void OnNameChanged(object? sender, TextChangedEventArgs e)
	{
		NameError.IsVisible = false;
		if (_photo is null)
			InitialLabel.Text = MockProfile.Initial(e.NewTextValue ?? "");
	}

	// Name: 2 to 16 characters, emoji allowed (an emoji counts as one character).
	private async void OnSaveTapped(object? sender, TappedEventArgs e)
	{
		var name = (NameEntry.Text ?? "").Trim();
		var length = MockProfile.VisibleLength(name);
		if (length < MockProfile.MinNameLength || length > MockProfile.MaxNameLength)
		{
			NameError.Text = length == 0
				? "Please enter a name"
				: $"Use {MockProfile.MinNameLength} to {MockProfile.MaxNameLength} characters";
			NameError.IsVisible = true;
			return;
		}

		MockProfile.Name = name;
		MockProfile.Photo = _photo;
		await Shell.Current.GoToAsync("..");
	}

	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
