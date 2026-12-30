namespace Meowtine.Core;

// One habit, like "Drink water".
public class Habit
{
    // Version 7 ids start with the time, so sorting by id puts the oldest habit first.
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = "";
    public Days Days { get; set; } = Days.Every;
    public bool Napping { get; set; }
    public bool Remind { get; set; }                              // used in stage 7
    public TimeOnly RemindAt { get; set; } = new TimeOnly(9, 0);  // used in stage 7

    // The first day this habit existed, so the Week screen
    // doesn't show nap days from before that.
    public DateOnly StartedOn { get; set; } = DateOnly.FromDateTime(DateTime.Now);

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeletedAt { get; set; }

    public bool IsDueOn(DateOnly day) =>
        DeletedAt is null && !Napping && Days.HasFlag(day.DayOfWeek.ToDays());
}
