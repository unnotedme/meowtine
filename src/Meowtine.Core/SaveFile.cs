namespace Meowtine.Core;

// Everything the app remembers. This is what gets saved on the device.
public class SaveFile
{
    public List<Habit> Habits { get; set; } = [];
    public List<HabitDay> Days { get; set; } = [];
    public List<LedgerRow> Ledger { get; set; } = [];
    public List<CatName> Cats { get; set; } = [];
    public List<EquippedItem> Equipped { get; set; } = [];
    public string ActiveBreed { get; set; } = "orange";
    public DisplaySettings Display { get; set; } = new();

    // Reminders. Nothing is sent during quiet hours.
    public bool RemindersOn { get; set; } = true;
    public TimeOnly QuietFrom { get; set; } = new(23, 0);
    public TimeOnly QuietTo { get; set; } = new(7, 0);

    // For ActiveBreed and settings. It starts at 1970, so a blank new save
    // never looks newer than a real one.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UnixEpoch;

    // What a brand new player starts with.
    public static SaveFile New()
    {
        var save = new SaveFile();
        save.Ledger.Add(new LedgerRow("welcome", "start", 15, DateTimeOffset.UtcNow));
        return save;
    }
}
