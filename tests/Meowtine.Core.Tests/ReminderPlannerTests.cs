using Meowtine.Core;

namespace Meowtine.Core.Tests;

public class ReminderPlannerTests
{
    [Theory]
    [InlineData(23, 30, true)]
    [InlineData(6, 59, true)]
    [InlineData(7, 0, false)]
    [InlineData(12, 0, false)]
    public void Quiet_hours_can_pass_midnight(int hour, int minute, bool quiet)
    {
        var result = ReminderPlanner.IsQuiet(new(hour, minute), new(23, 0), new(7, 0));

        Assert.Equal(quiet, result);
    }
}
