namespace Meowtine.Core;

// One paw print: was this habit done on this day?
public class HabitDay
{
    public Guid HabitId { get; set; }
    public DateOnly Day { get; set; }
    public bool Done { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
