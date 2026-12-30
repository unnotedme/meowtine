namespace Meowtine.Core;

// Changing cats costs fish, so every change is a row in the fish ledger.
// Its Ref says which cats it was about, such as "orange>tabby:1f0c…".
public static class CatSwitch
{
    public const string Reason = "switch";
    public const int Price = 20;

    public static string NewRef(string from, string to) => $"{from}>{to}:{Guid.NewGuid():N}";

    public static bool IsValid(string reference) =>
        reference.Split('>', ':') is [var from, var to, var id]
        && Catalog.Breeds.Any(b => b.Id == from)
        && Catalog.Breeds.Any(b => b.Id == to)
        && Guid.TryParse(id, out _);

    // Makes the active cat match the ledger: the latest change that was paid for wins.
    // Two devices that were offline can spend the same fish. Then the latest
    // changes are undone, until there are enough fish again.
    // Fish taken back after a refund don't count here: the player keeps their cat,
    // and earns those fish back instead.
    public static void Settle(SaveFile save)
    {
        var fish = save.Ledger.Where(row => row.Reason != MoneyBack.Reason).Sum(row => row.Amount);
        var changes = save.Ledger.Where(row => row.Reason == Reason)
            .OrderBy(row => row.CreatedAt).ThenBy(row => row.Ref, StringComparer.Ordinal).ToList();

        while (changes.Count > 0 && fish < 0)
        {
            var undone = changes[^1];
            changes.RemoveAt(changes.Count - 1);
            save.Ledger.Remove(undone);
            save.ActiveBreed = undone.Ref.Split('>')[0];
            fish -= undone.Amount;
        }

        if (changes.Count > 0) save.ActiveBreed = changes[^1].Ref.Split('>', ':')[1];
    }
}
