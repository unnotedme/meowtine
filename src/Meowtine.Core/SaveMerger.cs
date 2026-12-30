namespace Meowtine.Core;

public static class SaveMerger
{
    public static SaveFile Merge(SaveFile a, SaveFile b)
    {
        var newest = a.UpdatedAt >= b.UpdatedAt ? a : b;

        var merged = new SaveFile
        {
            ActiveBreed = newest.ActiveBreed,
            Display = newest.Display,
            RemindersOn = newest.RemindersOn,
            QuietFrom = newest.QuietFrom,
            QuietTo = newest.QuietTo,
            UpdatedAt = newest.UpdatedAt,
            Habits = Newest(a.Habits, b.Habits, h => h.Id, h => h.UpdatedAt)
                .OrderBy(h => h.StartedOn).ThenBy(h => h.Id).ToList(), // the same order on every device
            Days = Newest(a.Days, b.Days, d => (d.HabitId, d.Day), d => d.UpdatedAt),
            Cats = Newest(a.Cats, b.Cats, c => c.Breed, c => c.UpdatedAt),
            Equipped = Newest(a.Equipped, b.Equipped, e => e.Slot, e => e.UpdatedAt),

            // Ledger rows never change, so keep one of each.
            Ledger = a.Ledger.Concat(b.Ledger).DistinctBy(r => (r.Reason, r.Ref)).ToList(),
        };

        CatSwitch.Settle(merged); // the ledger decides which cat is active
        return merged;
    }

    // Puts both lists together, groups the copies of the same thing,
    // and keeps the latest one from each group.
    private static List<T> Newest<T, TKey>(
        List<T> a, List<T> b, Func<T, TKey> key, Func<T, DateTimeOffset> time) =>
        a.Concat(b).GroupBy(key).Select(copies => copies.MaxBy(time)!).ToList();
}
