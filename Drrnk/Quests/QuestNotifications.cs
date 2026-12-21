using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.Core.Models.AndroidOption;
using Drrnk.Server;

namespace Drrnk.Quests;

// "Your next quest is here" notifications, scheduled on this phone when the party starts, so they arrive even with
// the app closed and without network. The text is generic, so the quest itself never shows on the lock screen.
public static class QuestNotifications
{
	// Android limits how many alarms an app may set, so only the next ones are scheduled
	// (about 16 hours on High; a party rarely runs longer).
	private const int MaxScheduled = 50;
	private const int FirstId = 1000;

	// The "party is over" notification. Scheduled for the automatic end and shown when the end arrives,
	// with the same id, so the player never gets it twice.
	private const int PartyEndedId = 999;
	private const string PartyEndedText = "The party is over 🎉 Vote for your favourite photos!";

	// The library drops a notification that arrives later than this (its default is 1 minute). Inexact alarms are
	// often a few minutes late, so a late quest notification is still shown, up to an hour late.
	// Found in testing 2026-12-21: a notification that arrived 2 minutes late was silently dropped.
	private static readonly TimeSpan QuestLateLimit = TimeSpan.FromHours(1);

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

	// Schedules the quests after quest number `current`, and the "party is over" notification for the automatic end
	// (autoEnd), so it arrives even with the app closed. Android may deliver them a few minutes late while the phone
	// is idle (no "Alarms & reminders" permission, developer decision 2026-12-21); the in-app countdown is exact.
	public static async Task ScheduleAsync(QuestSchedule schedule, int current, DateTimeOffset autoEnd)
	{
		CancelAll();
		var now = DateTimeOffset.UtcNow;
		if (autoEnd > now)
			await ShowPartyEndedAsync(autoEnd);
		for (var n = current + 1; n <= current + MaxScheduled; n++)
		{
			var time = schedule.TimeOf(n);
			if (time >= autoEnd)
				break;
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
					Android = new AndroidScheduleOptions
					{
						ScheduleMode = AndroidScheduleMode.InexactAllowWhileIdle,
						AllowedDelay = QuestLateLimit,
					},
				},
			});
		}
	}

	// The "party is over" notification: at `at`, or right away when null.
	// (In the real app the server sends it with Firebase when the host ends the party.)
	public static Task ShowPartyEndedAsync(DateTimeOffset? at = null) =>
		LocalNotificationCenter.Current.Show(new NotificationRequest
		{
			NotificationId = PartyEndedId,
			Title = "Drrnk",
			Description = PartyEndedText,
			Schedule = at is null ? new NotificationRequestSchedule() : new NotificationRequestSchedule
			{
				NotifyTime = at.Value.LocalDateTime,
				Android = new AndroidScheduleOptions
				{
					ScheduleMode = AndroidScheduleMode.InexactAllowWhileIdle,
					AllowedDelay = PartyLimits.FreeLog, // still worth showing while voting is open
				},
			},
		});

	// When the party ends or the player leaves. Also clears quest notifications already showing.
	public static void CancelAll()
	{
		LocalNotificationCenter.Current.CancelAll();
		LocalNotificationCenter.Current.ClearAll();
	}
}
