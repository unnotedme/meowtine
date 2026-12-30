using Meowtine.Core;
namespace Meowtine.Core.Tests;
public class ReminderPlanTests
{
    static readonly DateTime Now = new(2027, 1, 4, 8, 0, 0); // Monday
    static SaveFile S(int n = 1, Days d = Days.Every, int hour = 9) { var s = SaveFile.New(); for (var i = 0; i < n; i++) { new Game(s).SaveHabit(null, "h" + i, d, false); s.Habits[i].Remind = true; s.Habits[i].RemindAt = new(hour, 0); } return s; }
    [Fact] public void Seven_days() => Assert.Equal(7, ReminderPlanner.Plan(S(), Now).Count);
    [Fact] public void Only_chosen_days() => Assert.Equal(new DateTime(2027, 1, 6, 9, 0, 0), ReminderPlanner.Plan(S(d: Days.Wed), Now).Single().When);
    [Fact] public void Not_in_the_past() => Assert.Equal(6, ReminderPlanner.Plan(S(hour: 7), Now).Count);
    [Fact] public void Not_when_done() { var s = S(); new Game(s).Toggle(s.Habits[0].Id, new(2027, 1, 4)); Assert.Equal(6, ReminderPlanner.Plan(s, Now).Count); }
    [Fact] public void Not_in_quiet_hours() => Assert.Empty(ReminderPlanner.Plan(S(hour: 23), Now));
    [Fact] public void At_most_60() => Assert.Equal(60, ReminderPlanner.Plan(S(20), Now).Count);
    [Fact] public void Off_means_none() { var s = S(); s.RemindersOn = false; Assert.Empty(ReminderPlanner.Plan(s, Now)); }
}
