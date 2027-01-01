using Foundation;
using Meowtine.Core;
using UIKit;
using UserNotifications;

namespace Meowtine.Phone;

// Keeps the IReminders promise on an iPhone. The phone sends them itself,
// so they arrive without internet and while the app is closed.
public class PhoneReminders : IReminders
{
    private static UNUserNotificationCenter Center => UNUserNotificationCenter.Current;

    public async Task<ReminderPermission> PermissionAsync() =>
        (await Center.GetNotificationSettingsAsync()).AuthorizationStatus switch
        {
            UNAuthorizationStatus.NotDetermined => ReminderPermission.NotAsked,
            UNAuthorizationStatus.Denied => ReminderPermission.Refused,
            _ => ReminderPermission.Allowed,
        };

    public async Task<ReminderPermission> AskAsync()
    {
        await Center.RequestAuthorizationAsync(UNAuthorizationOptions.Alert | UNAuthorizationOptions.Sound);
        return await PermissionAsync();
    }

    public async Task ReplaceAsync(IReadOnlyList<Reminder> reminders)
    {
        Center.RemoveAllPendingNotificationRequests();
        if (await PermissionAsync() != ReminderPermission.Allowed) return;

        foreach (var reminder in reminders)
        {
            var message = new UNMutableNotificationContent
            {
                Title = reminder.From,
                Body = reminder.Text,
                Sound = UNNotificationSound.Default,
            };
            var when = new NSDateComponents
            {
                Year = reminder.When.Year, Month = reminder.When.Month, Day = reminder.When.Day,
                Hour = reminder.When.Hour, Minute = reminder.When.Minute,
            };

            await Center.AddNotificationRequestAsync(UNNotificationRequest.FromIdentifier(
                Guid.NewGuid().ToString(), message, UNCalendarNotificationTrigger.CreateTrigger(when, repeats: false)));
        }
    }

    public async Task OpenSettingsAsync() => await UIApplication.SharedApplication.OpenUrlAsync(
        new NSUrl(UIApplication.OpenSettingsUrlString), new UIApplicationOpenUrlOptions());
}
