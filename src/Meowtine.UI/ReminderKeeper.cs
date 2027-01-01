using Meowtine.Core;

namespace Meowtine.UI;

// Keeps the phone's list of waiting reminders the same as the game.
// Ticking a habit, for example, removes today's reminder for it.
public class ReminderKeeper(GameState state, IReminders reminders)
{
    private List<Reminder> waiting = [];
    private Task last = Task.CompletedTask;
    private bool started;

    public void Start()
    {
        if (started) return;

        started = true;
        state.Changed += Update;
        Update(always: true); // a new day needs a new list, even if nothing changed
    }

    public void Update() => Update(always: false);

    public void Update(bool always)
    {
        if (state.Game is not { } game) return;

        var plan = ReminderPlanner.Plan(game.Save, DateTime.Now);
        if (!always && plan.SequenceEqual(waiting)) return;

        waiting = plan;
        last = AfterAsync(last, plan); // one at a time, in order
    }

    // Gives back true when the phone may show reminders.
    public async Task<bool> AskAsync()
    {
        var allowed = await reminders.AskAsync() == ReminderPermission.Allowed;
        if (allowed) Update(always: true); // the phone ignores reminders from before it said yes
        return allowed;
    }

    private async Task AfterAsync(Task previous, List<Reminder> plan)
    {
        await previous;
        try
        {
            await reminders.ReplaceAsync(plan);
        }
        catch (Exception e)
        {
            // A reminder that can't be set must never stop someone from ticking a habit.
            Console.Error.WriteLine($"Reminders were not set: {e.Message}");
        }
    }
}
