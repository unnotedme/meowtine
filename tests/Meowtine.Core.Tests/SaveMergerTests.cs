using Meowtine.Core;

namespace Meowtine.Core.Tests;

public class SaveMergerTests
{
    [Fact]
    public void The_latest_edit_wins()
    {
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var phone = new SaveFile { Habits = [new Habit { Id = id, Name = "Old", UpdatedAt = now }] };
        var laptop = new SaveFile { Habits = [new Habit { Id = id, Name = "New", UpdatedAt = now.AddMinutes(1) }] };

        Assert.Equal("New", SaveMerger.Merge(phone, laptop).Habits.Single().Name);
        Assert.Equal("New", SaveMerger.Merge(laptop, phone).Habits.Single().Name);
    }

    [Fact]
    public void The_same_payment_counts_once()
    {
        var row = new LedgerRow("habit", "x:2027-01-04", 5, DateTimeOffset.UtcNow);
        var merged = SaveMerger.Merge(new SaveFile { Ledger = [row] }, new SaveFile { Ledger = [row] });

        Assert.Single(merged.Ledger);
    }
}
