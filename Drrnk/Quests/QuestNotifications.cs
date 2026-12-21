using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.Core.Models.AndroidOption;

namespace Drrnk.Quests;

// "Your next quest is here" notifications, scheduled on this phone when the party starts, so they arrive even with
// the app closed and without network. The text is generic, so the quest itself never shows on the lock screen.
public static class QuestNotifications
{
	// Android limits how many alarms an app may set, so only the next ones are scheduled
	// (about 16 hours on High; a party rarely runs longer).
	private const int MaxScheduled = 50;
	private const int FirstId = 1000;

	// Android 13+ asks the user once. Called when creating or joining a party, never on first launch.
	// If the user says no, the party still works; quests just show up in the app only.
	public static async Task AskPermissionAsync()
	{
		try
		{
			if (!await LocalNotificationCenter.Current.AreNotificationsEnabled())
				await LocalNotificationCenter.Current.RequestNotificationPermission();
		}
		catch (Exception)
		{
			// Asking failed; carry on without notifications.
		}
	}

	// Schedules the quests after quest number `current`. Android may deliver them a few minutes late while the phone
	// is idle (no "Alarms & reminders" permission, developer decision 2026-12-21); the in-app countdown is exact.
	public static async Task ScheduleAsync(QuestSchedule schedule, int current)
	{
		CancelAll();
		var now = DateTimeOffset.UtcNow;
		for (var n = current + 1; n <= current + MaxScheduled; n++)
		{
			var time = schedule.TimeOf(n);
			if (time <= now)
				continue;
			await LocalNotificationCenter.Current.Show(new NotificationRequest
			{
				NotificationId = FirstId + n,
				Title = "Drrnk",
				Description = "Your next quest is here 🍻",
				Schedule = new NotificationRequestSchedule
				{
					NotifyTime = time.LocalDateTime,
					Android = new AndroidScheduleOptions { ScheduleMode = AndroidScheduleMode.InexactAllowWhileIdle },
				},
			});
		}
	}

	// When the party ends or the player leaves. Also clears quest notifications already showing.
	public static void CancelAll()
	{
		LocalNotificationCenter.Current.CancelAll();
		LocalNotificationCenter.Current.ClearAll();
	}
}
