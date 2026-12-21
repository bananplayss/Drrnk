using Drrnk.Server;

namespace Drrnk.Pages;

public partial class ProfilePage : ContentPage
{
	// The photo shown here: the saved one, a newly taken one (still in the temporary folder), or null.
	// It's only saved when the player taps Save.
	private string? _photo;

	public ProfilePage()
	{
		InitializeComponent();
		NameEntry.Text = Profile.Name;
		_photo = Profile.Photo;
		ShowPhoto();
	}

	// Camera only (no gallery).
	private async void OnTakePhotoTapped(object? sender, TappedEventArgs e)
	{
		var taken = await Camera.TakePhotoAsync(Camera.ProfilePhotoSize);
		if (taken is null)
			return;
		DiscardNewPhoto();
		_photo = taken;
		ShowPhoto();
	}

	private void OnRemovePhotoTapped(object? sender, TappedEventArgs e)
	{
		DiscardNewPhoto();
		_photo = null;
		ShowPhoto();
	}

	// Deletes a photo taken on this screen that hasn't been saved.
	private void DiscardNewPhoto()
	{
		if (_photo != Profile.Photo)
			Camera.Delete(_photo);
	}

	private void ShowPhoto()
	{
		var hasPhoto = _photo is not null;
		PhotoImage.Source = _photo;
		PhotoImage.IsVisible = hasPhoto;
		RemovePhotoButton.IsVisible = hasPhoto;
		InitialLabel.Text = Profile.Initial(NameEntry.Text ?? "");
	}

	private void OnNameChanged(object? sender, TextChangedEventArgs e)
	{
		NameError.IsVisible = false;
		if (_photo is null)
			InitialLabel.Text = Profile.Initial(e.NewTextValue ?? "");
	}

	// Name: 2 to 16 characters, emoji allowed (an emoji counts as one character).
	private async void OnSaveTapped(object? sender, TappedEventArgs e)
	{
		var name = (NameEntry.Text ?? "").Trim();
		var length = Profile.VisibleLength(name);
		if (length < Profile.MinNameLength || length > Profile.MaxNameLength)
		{
			NameError.Text = length == 0
				? "Please enter a name"
				: $"Use {Profile.MinNameLength} to {Profile.MaxNameLength} characters";
			NameError.IsVisible = true;
			return;
		}

		Profile.Name = name;
		Profile.SetPhoto(_photo);
		_photo = Profile.Photo;

		// In a party, everyone sees the change right away.
		if (Backend.Party.Current is not null)
		{
			try
			{
				await Backend.Party.UpdateProfileAsync(Profile.Info);
			}
			catch (PartyException ex)
			{
				NameError.Text = ex.Message;
				NameError.IsVisible = true;
				return;
			}
		}
		await Shell.Current.GoToAsync("..");
	}

	// Leaving without Save (← or Android back) throws away a newly taken photo.
	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		DiscardNewPhoto();
		_photo = Profile.Photo;
	}

	private async void OnBackTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}
