namespace Meowtine.Core;

// What the Week screen shows for one habit on one day.
public enum DayMark { Blank, Paw, Nap }

// The rules of Meowtine. No screens and no saving in here, just rules.
public class Game(SaveFile save)
{
    public const int FishPerHabit = 5;
    public const int HabitsForGlitch = 30;

    public SaveFile Save { get; } = save;

    // ---- Fish ----

    // The balance is always the sum of the list, so it can never drift.
    public int Fish => Save.Ledger.Sum(row => row.Amount);

    public int HabitsDone => Save.Ledger.Count(row => row.Reason == "habit");

    // ---- Habits ----

    public List<Habit> Habits => Save.Habits.Where(h => h.DeletedAt is null).ToList();

    public List<Habit> DueOn(DateOnly day) => Save.Habits.Where(h => h.IsDueOn(day)).ToList();

    public bool IsDone(Guid habitId, DateOnly day) =>
        Save.Days.Any(d => d.HabitId == habitId && d.Day == day && d.Done);

    public bool AllDoneOn(DateOnly day)
    {
        var due = DueOn(day);
        return due.Count > 0 && due.All(h => IsDone(h.Id, day));
    }

    // True when this habit already earned its fish on this day.
    public bool HasPaid(Guid habitId, DateOnly day) =>
        Save.Ledger.Any(row => row.Reason == "habit" && row.Ref == PaymentRef(habitId, day));

    // Ticks a habit if it is not done, unticks it if it is.
    // Gives back true when this tick earned fish.
    public bool Toggle(Guid habitId, DateOnly day)
    {
        var record = Save.Days.FirstOrDefault(d => d.HabitId == habitId && d.Day == day);
        if (record is null)
        {
            record = new HabitDay { HabitId = habitId, Day = day };
            Save.Days.Add(record);
        }

        record.Done = !record.Done;
        record.UpdatedAt = DateTimeOffset.UtcNow;

        return record.Done && AddToLedger("habit", PaymentRef(habitId, day), FishPerHabit);
    }

    // Makes a new habit when id is null, or changes an existing one.
    // Leaving remind out keeps whatever the habit already had.
    public void SaveHabit(Guid? id, string name, Days days, bool napping,
        bool? remind = null, TimeOnly? remindAt = null)
    {
        var habit = Save.Habits.FirstOrDefault(h => h.Id == id);
        if (habit is null)
        {
            habit = new Habit();
            Save.Habits.Add(habit);
        }

        habit.Name = name.Trim();
        habit.Days = days;
        habit.Napping = napping;
        habit.Remind = remind ?? habit.Remind;
        habit.RemindAt = remindAt ?? habit.RemindAt;
        habit.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void DeleteHabit(Guid id)
    {
        var habit = Save.Habits.First(h => h.Id == id);
        habit.DeletedAt = DateTimeOffset.UtcNow;
        habit.UpdatedAt = DateTimeOffset.UtcNow;
    }

    // A nap is a past day when the habit was due and not done.
    public DayMark MarkFor(Habit habit, DateOnly day, DateOnly today)
    {
        if (IsDone(habit.Id, day)) return DayMark.Paw;

        var missed = day < today && day >= habit.StartedOn
            && habit.Days.HasFlag(day.DayOfWeek.ToDays());
        return missed ? DayMark.Nap : DayMark.Blank;
    }

    // ---- Cats ----

    public Breed Cat => Catalog.BreedById(Save.ActiveBreed);

    public string CatName => NameOf(Save.ActiveBreed);

    public bool GlitchUnlocked => HabitsDone >= HabitsForGlitch;

    public bool IsLocked(Breed breed) => breed.Locked && !GlitchUnlocked;

    public string NameOf(string breed) =>
        Save.Cats.FirstOrDefault(c => c.Breed == breed)?.Name ?? "";

    // The first cat is free, and so is giving your cat a new name.
    public int PriceToPlayWith(string breed) =>
        Save.Cats.Count == 0 || breed == Save.ActiveBreed ? 0 : CatSwitch.Price;

    // Gives back false when nothing changed.
    public bool ChooseCat(string breed, string name)
    {
        var price = PriceToPlayWith(breed);
        if (IsLocked(Catalog.BreedById(breed)) || Fish < price && price > 0) return false;

        if (price > 0) AddToLedger(CatSwitch.Reason, CatSwitch.NewRef(Save.ActiveBreed, breed), -price);

        var cat = Save.Cats.FirstOrDefault(c => c.Breed == breed);
        if (cat is null)
        {
            cat = new CatName { Breed = breed };
            Save.Cats.Add(cat);
        }

        cat.Name = name.Trim();
        cat.UpdatedAt = DateTimeOffset.UtcNow;
        Save.ActiveBreed = breed;
        Save.UpdatedAt = DateTimeOffset.UtcNow;
        return true;
    }

    // ---- Shop ----

    // Free items belong to everyone. The rest must be in the ledger.
    public bool Owns(Item item) =>
        item.Price == 0 || Save.Ledger.Any(row => row.Reason == "purchase" && row.Ref == item.Id);

    public bool Buy(Item item)
    {
        if (Owns(item) || Fish < item.Price) return false;

        AddToLedger("purchase", item.Id, -item.Price);
        PutOn(item);
        return true;
    }

    // What is in a slot now. A slot nobody has touched shows the starting room.
    public string? InSlot(string slot)
    {
        var equipped = Save.Equipped.FirstOrDefault(e => e.Slot == slot);
        var id = equipped is null ? Catalog.StartingRoom.GetValueOrDefault(slot) : equipped.ItemId;

        // Only things you own can be on.
        var item = Catalog.Items.FirstOrDefault(i => i.Id == id && i.Slot == slot);
        return item is not null && Owns(item) ? id : Catalog.StartingRoom.GetValueOrDefault(slot);
    }

    public bool IsOn(Item item) => InSlot(item.Slot) == item.Id;

    public List<string> Wearing => ItemsIn(Catalog.CatSlots);

    public List<string> RoomItems => ItemsIn(Catalog.RoomSlots);

    // Puts an item on, or takes it off if it is already on.
    // A room always needs wallpaper, so that only swaps.
    public void PutOn(Item item)
    {
        var takeOff = IsOn(item);
        if (takeOff && item.Slot == "wall") return;

        var slot = Save.Equipped.FirstOrDefault(e => e.Slot == item.Slot);
        if (slot is null)
        {
            slot = new EquippedItem { Slot = item.Slot };
            Save.Equipped.Add(slot);
        }

        slot.ItemId = takeOff ? null : item.Id;
        slot.UpdatedAt = DateTimeOffset.UtcNow;
    }

    // ---- Settings ----

    public void ChangeDisplay(Action<DisplaySettings> change)
    {
        change(Save.Display);
        Save.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeReminders(bool on, TimeOnly quietFrom, TimeOnly quietTo)
    {
        Save.RemindersOn = on;
        Save.QuietFrom = quietFrom;
        Save.QuietTo = quietTo;
        Save.UpdatedAt = DateTimeOffset.UtcNow;
    }

    // ---- Helpers ----

    private List<string> ItemsIn(IEnumerable<Slot> slots) =>
        slots.Select(s => InSlot(s.Id)).OfType<string>().ToList();

    private static string PaymentRef(Guid habitId, DateOnly day) => $"{habitId}:{day:yyyy-MM-dd}";

    // Adds a row only if the same reason and ref are not there yet.
    // This is what stops people earning fish twice for one habit.
    private bool AddToLedger(string reason, string reference, int amount)
    {
        if (Save.Ledger.Any(row => row.Reason == reason && row.Ref == reference)) return false;

        Save.Ledger.Add(new LedgerRow(reason, reference, amount, DateTimeOffset.UtcNow));
        return true;
    }
}
