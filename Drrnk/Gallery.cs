namespace Drrnk;

// Saves a photo to the phone's gallery (Pictures/Drrnk), free for everyone. Only when the user taps ⬇:
// quest photos are never copied to the gallery automatically.
public static class Gallery
{
	// Returns null when saved, otherwise a message for the user.
	public static async Task<string?> SaveAsync(string path)
	{
		if (!File.Exists(path))
			return "This photo isn't available any more";
#if ANDROID
		var extension = Path.GetExtension(path).ToLowerInvariant();
		var mime = extension == ".png" ? "image/png" : "image/jpeg";
		var name = $"Drrnk_{DateTime.Now:yyyyMMdd_HHmmss}_{Random.Shared.Next(1000):000}{extension}";
		try
		{
			if (OperatingSystem.IsAndroidVersionAtLeast(29))
			{
				// Android 10+: no permission needed to add photos to the gallery.
				var resolver = Android.App.Application.Context.ContentResolver!;
				var values = new Android.Content.ContentValues();
				values.Put(Android.Provider.MediaStore.IMediaColumns.DisplayName, name);
				values.Put(Android.Provider.MediaStore.IMediaColumns.MimeType, mime);
				values.Put(Android.Provider.MediaStore.IMediaColumns.RelativePath, "Pictures/Drrnk");
				values.Put(Android.Provider.MediaStore.IMediaColumns.IsPending, 1);
				var uri = resolver.Insert(Android.Provider.MediaStore.Images.Media.ExternalContentUri!, values)
					?? throw new IOException("No gallery entry");
				await using (var output = resolver.OpenOutputStream(uri) ?? throw new IOException("Can't write"))
				await using (var input = File.OpenRead(path))
					await input.CopyToAsync(output);
				values.Clear();
				values.Put(Android.Provider.MediaStore.IMediaColumns.IsPending, 0);
				resolver.Update(uri, values, null, null);
			}
			else
			{
				// Android 9 and older need the storage permission (only asked there; see AndroidManifest.xml).
				if (await Permissions.RequestAsync<Permissions.StorageWrite>() != PermissionStatus.Granted)
					return "Drrnk needs storage access to save photos";
#pragma warning disable CA1422 // the old API is the right one on these versions
				var pictures = Android.OS.Environment.GetExternalStoragePublicDirectory(Android.OS.Environment.DirectoryPictures)!.AbsolutePath;
#pragma warning restore CA1422
				var folder = Path.Combine(pictures, "Drrnk");
				Directory.CreateDirectory(folder);
				var target = Path.Combine(folder, name);
				File.Copy(path, target);
				Android.Media.MediaScannerConnection.ScanFile(Android.App.Application.Context, [target], [mime], null);
			}
			return null;
		}
		catch (Exception)
		{
			return "Couldn't save the photo";
		}
#else
		await Task.CompletedTask;
		return "Saving photos isn't supported here yet";
#endif
	}
}
