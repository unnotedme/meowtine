using Meowtine.Core;
using Microsoft.EntityFrameworkCore;

namespace Meowtine.Api;

public class SaveRepository(AppDb db)
{
    public const string PaidFish = "pack";

    public async Task<SaveFile> MergeAsync(Guid userId, SaveFile incoming)
    {
        // Never trust amounts sent by a device. Work them out again here.
        // Only the server adds fish that were paid for, or takes them back, so those are thrown away.
        incoming.Ledger = incoming.Ledger
            .Where(row => row.Reason is not (PaidFish or MoneyBack.Reason))
            .Select(row => row with { Amount = AmountFor(row) })
            .Where(row => row.Amount != 0)
            .DistinctBy(row => (row.Reason, row.Ref))
            .ToList();

        var stored = await LoadAsync(userId);

        // Check cat changes only after merging: a device may have spent fish it bought,
        // and those are in the stored save.
        var merged = SaveMerger.Merge(stored ?? incoming, incoming);

        // Without a paid change, the cat stays the one we already know.
        if (stored is not null && !stored.Ledger.Concat(merged.Ledger).Any(row => row.Reason == CatSwitch.Reason))
            merged.ActiveBreed = stored.ActiveBreed;

        // Someone who has not picked a cat yet has nothing to back up.
        if (merged.Cats.Count == 0) return merged;

        await StoreAsync(userId, merged);
        return merged;
    }

    private static int AmountFor(LedgerRow row) => row.Reason switch
    {
        "welcome" when row.Ref == "start" => 15,
        "habit" => Game.FishPerHabit,
        "purchase" => -(Catalog.Items.FirstOrDefault(i => i.Id == row.Ref)?.Price ?? 0),
        CatSwitch.Reason when CatSwitch.IsValid(row.Ref) => -CatSwitch.Price,
        _ => 0,
    };

    public async Task<SaveFile?> LoadAsync(Guid userId)
    {
        var player = await db.Players.FindAsync(userId);
        if (player is null) return null;

        var habits = await db.Habits.Where(h => h.UserId == userId).ToListAsync();
        var ids = habits.Select(h => h.Id).ToList();
        var days = await db.HabitDays.Where(d => ids.Contains(d.HabitId)).ToListAsync();
        var cats = await db.Cats.Where(c => c.UserId == userId).ToListAsync();
        var worn = await db.Equipped.Where(e => e.UserId == userId).ToListAsync();
        var fish = await db.FishLedger.Where(f => f.UserId == userId).ToListAsync();

        return new SaveFile
        {
            ActiveBreed = player.ActiveBreed,
            Display = new DisplaySettings
            {
                TextSize = player.TextSize,
                PlainTitles = player.PlainTitles,
                HighContrast = player.HighContrast,
                ReduceMotion = player.ReduceMotion,
            },
            RemindersOn = player.RemindersOn,
            QuietFrom = player.QuietFrom,
            QuietTo = player.QuietTo,
            UpdatedAt = player.UpdatedAt,
            Habits = [.. habits],
            Days = [.. days],
            Cats = [.. cats],
            Equipped = [.. worn],
            Ledger = fish.Select(f => new LedgerRow(f.Reason, f.Ref, f.Amount, f.CreatedAt)).ToList(),
        };
    }

    private async Task StoreAsync(Guid userId, SaveFile save)
    {
        var habitIds = save.Habits.Select(h => h.Id).ToHashSet();
        if (await db.Habits.AnyAsync(h => habitIds.Contains(h.Id) && h.UserId != userId))
            throw new InvalidOperationException("That habit belongs to someone else.");

        var player = await PutAsync(new PlayerRow { UserId = userId }, save, userId);
        player.TextSize = Math.Clamp(save.Display.TextSize, 1, 1.3);
        player.PlainTitles = save.Display.PlainTitles;
        player.HighContrast = save.Display.HighContrast;
        player.ReduceMotion = save.Display.ReduceMotion;

        foreach (var habit in save.Habits)
            await PutAsync(new HabitRow { Id = habit.Id, UserId = userId }, habit, habit.Id);

        foreach (var day in save.Days.Where(d => habitIds.Contains(d.HabitId)))
            await PutAsync(new HabitDayRow { HabitId = day.HabitId, Day = day.Day }, day, day.HabitId, day.Day);

        foreach (var cat in save.Cats)
            await PutAsync(new CatRow { UserId = userId, Breed = cat.Breed }, cat, userId, cat.Breed);

        foreach (var item in save.Equipped)
            await PutAsync(new EquippedRow { UserId = userId, Slot = item.Slot }, item, userId, item.Slot);

        foreach (var row in save.Ledger)
            await PutAsync(new FishRow { UserId = userId, Reason = row.Reason, Ref = row.Ref }, row,
                userId, row.Reason, row.Ref);

        // A change of cat that was undone gives its fish back.
        var kept = save.Ledger.Where(r => r.Reason == CatSwitch.Reason).Select(r => r.Ref).ToHashSet();
        db.RemoveRange(db.FishLedger.Local.Where(f => f.Reason == CatSwitch.Reason && !kept.Contains(f.Ref)).ToList());

        await db.SaveChangesAsync(); // everything is saved together, or nothing is
    }

    // Finds the row by its key, or adds a new one. Then copies over
    // every value that has the same name.
    private async Task<T> PutAsync<T>(T blank, object values, params object[] key) where T : class
    {
        var row = await db.FindAsync<T>(key);
        if (row is null)
        {
            row = blank;
            db.Add(row);
        }

        db.Entry(row).CurrentValues.SetValues(values);
        return row;
    }
}
