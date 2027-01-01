namespace Meowtine.Core;

// One message from the cat: when, from whom and what it says.
public record Reminder(DateTime When, string From, string Text);

// Works out which reminders the phone should send in the next seven days.
// If nobody opens the app for a week, they stop. That is kinder than nagging forever.

public static class ReminderPlanner
{
    // iPhones keep at most 64 waiting notifications, so stay under that.
    private const int Most = 60;

    public static List<Reminder> Plan(SaveFile save, DateTime now)
    {
        if (!save.RemindersOn) return [];

        var game = new Game(save);
        var today = DateOnly.FromDateTime(now);

        return Enumerable.Range(0, 7)
            .Select(today.AddDays)
            .SelectMany(day => game.DueOn(day)
                .Where(h => h.Remind && !IsQuiet(h.RemindAt, save.QuietFrom, save.QuietTo))
                .Where(h => !game.IsDone(h.Id, day))
                .Select(h => new Reminder(day.ToDateTime(h.RemindAt), game.CatName, game.Cat.Remind(h.Name))))
            .Where(r => r.When > now)
            .OrderBy(r => r.When)
            .Take(Most)
            .ToList();
    }

    public static bool IsQuiet(TimeOnly time, TimeOnly from, TimeOnly to) =>
        from <= to
            ? time >= from && time < to    // such as 13:00 to 15:00
            : time >= from || time < to;   // passes midnight, such as 23:00 to 07:00
}
