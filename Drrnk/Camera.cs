namespace Drrnk;

// Takes a photo with the phone's own camera app (camera only, never the gallery).
// Every photo is re-saved as a JPEG: shrunk to a size limit, turned the right way up,
// and stripped of its metadata (including the GPS location).
public static class Camera
{
	public const int QuestPhotoSize = 2560;
	public const int ProfilePhotoSize = 1024;
	private const int JpegQuality = 92;

	// Returns the path of the new photo in the app's temporary folder,
	// or null if the user cancelled or the camera can't be used.
	public static async Task<string?> TakePhotoAsync(int maxSize)
	{
		if (!MediaPicker.Default.IsCaptureSupported)
		{
			await Alert("No camera", "This phone has no camera Drrnk can use.");
			return null;
		}

		FileResult? photo;
		try
		{
			photo = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions
			{
				MaximumWidth = maxSize,
				MaximumHeight = maxSize,
				CompressionQuality = JpegQuality,
				RotateImage = true,
				PreserveMetaData = false,
			});
		}
		catch (PermissionException)
		{
			var openSettings = await Shell.Current.DisplayAlertAsync("Camera access needed",
				"Drrnk needs the camera to take your photos. You can allow it in the app settings.",
				"Open settings", "Not now");
			if (openSettings)
				AppInfo.Current.ShowSettingsUI();
			return null;
		}

		if (photo is null)
			return null; // cancelled

		// A new file name every time, so an image shown earlier is never reused from cache.
		var path = Path.Combine(FileSystem.CacheDirectory, $"photo_{Guid.NewGuid():N}.jpg");
		await using (var source = await photo.OpenReadAsync())
		await using (var target = File.Create(path))
			await source.CopyToAsync(target);

		// MediaPicker leaves its own copy in a folder of the cache; remove it so copies don't pile up.
		var leftover = photo.FullPath;
		if (leftover.StartsWith(FileSystem.CacheDirectory) && File.Exists(leftover))
		{
			File.Delete(leftover);
			var folder = Path.GetDirectoryName(leftover);
			if (folder is not null && folder != FileSystem.CacheDirectory && !Directory.EnumerateFileSystemEntries(folder).Any())
				Directory.Delete(folder);
		}
		return path;
	}

	public static void Delete(string? path)
	{
		if (path is not null && File.Exists(path))
			File.Delete(path);
	}

	private static Task Alert(string title, string message) =>
		Shell.Current.DisplayAlertAsync(title, message, "OK");
}
