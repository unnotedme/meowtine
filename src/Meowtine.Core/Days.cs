namespace Meowtine.Core;

// Each day is a power of two, so one number can hold any mix of days.
// Mon + Wed = 1 + 4 = 5.
[Flags]
public enum Days
{
    None = 0,
    Mon = 1, Tue = 2, Wed = 4, Thu = 8, Fri = 16, Sat = 32, Sun = 64,
    Weekdays = 31,
    Weekends = 96,
    Every = 127
}

public static class DaysHelper
{
    public static readonly Days[] Week =
        [Days.Mon, Days.Tue, Days.Wed, Days.Thu, Days.Fri, Days.Sat, Days.Sun];

    public static Days ToDays(this DayOfWeek day) =>
        day == DayOfWeek.Sunday ? Days.Sun : (Days)(1 << ((int)day - 1));

    // Sunday is 0 in .NET, so this counts how many days ago Monday was.
    public static DateOnly MondayOf(DateOnly day) =>
        day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    public static string ToText(this Days days) => days switch
    {
        Days.None => "Pick at least one day",
        Days.Every => "Every day",
        Days.Weekdays => "Weekdays",
        Days.Weekends => "Weekends",
        _ => string.Join(", ", Week.Where(d => days.HasFlag(d))),
    };
}
