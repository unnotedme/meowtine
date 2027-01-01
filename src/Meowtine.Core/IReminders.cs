namespace Meowtine.Core;

public enum ReminderPermission { NotAsked, Allowed, Refused }

// A promise, like ISaveStore: "whoever says this can send reminders".
// Only the phone app can. The browser uses NoReminders.
public interface IReminders
{
    Task<ReminderPermission> PermissionAsync();

    // Shows the phone's own question. Phones only ask once, so later calls just give the answer.
    Task<ReminderPermission> AskAsync();

    // Throws away everything that was waiting and waits for these instead.
    Task ReplaceAsync(IReadOnlyList<Reminder> reminders);

    // Opens this app's page in the phone's settings.
    Task OpenSettingsAsync();
}

public class NoReminders : IReminders
{
    public Task<ReminderPermission> PermissionAsync() => Task.FromResult(ReminderPermission.Refused);
    public Task<ReminderPermission> AskAsync() => PermissionAsync();
    public Task ReplaceAsync(IReadOnlyList<Reminder> reminders) => Task.CompletedTask;
    public Task OpenSettingsAsync() => Task.CompletedTask;
}
