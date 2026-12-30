using Meowtine.Core;

namespace Meowtine.UI;

// Holds the one Game that every screen shares, saves after each change,
// and backs up to the server when someone is logged in.
public class GameState(ISaveStore store, AccountService account)
{
    private Task? running;  // the backup happening now
    private bool again;     // something changed while it was happening

    public Game? Game { get; private set; }
    public string? Email { get; private set; }    // nothing means a guest
    public Backup Backup { get; private set; }

    // A message for the first screen, such as "You are logged out."
    public string Notice { get; private set; } = "";

    public bool HasCat => Game is { Save.Cats.Count: > 0 };

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    // Screens listen to this so they can redraw.
    public event Action? Changed;

    public void Redraw() => Changed?.Invoke();

    // ---- Playing ----

    public async Task LoadAsync()
    {
        if (Game is not null) return; // already loaded

        await ReadDeviceAsync();
        _ = BackUpAsync(); // "_ =" means: start it, but do not wait
    }

    // Every change goes through here, so nobody can forget to save.
    public async Task DoAsync(Action<Game> change)
    {
        if (Game is null) return;

        change(Game);
        Redraw();

        // Logged out in another tab? Then this cat must not be saved here again.
        if (Email is not null && await store.LoadEmailAsync() != Email)
        {
            await ReadDeviceAsync();
            return;
        }

        // Meowtine may also be open in another tab.
        // Merging keeps the habits that were ticked there.
        if (await store.LoadAsync() is { } saved)
        {
            Game = new Game(SaveMerger.Merge(Game.Save, saved));
        }

        await store.SaveAsync(Game.Save);
        Redraw();
        _ = BackUpAsync();
    }

    private async Task ReadDeviceAsync()
    {
        Email = await store.LoadEmailAsync();
        Game = new Game(await store.LoadAsync() ?? SaveFile.New());
        Redraw();
    }

    // ---- Backup ----

    // Only one backup runs at a time. Asking again during one adds another round to it.
    public Task BackUpAsync()
    {
        if (Email is null || Game is null) return Task.CompletedTask;

        if (running is { IsCompleted: false })
        {
            again = true;
            return running;
        }

        return running = BackUpUntilDoneAsync();
    }

    private async Task BackUpUntilDoneAsync()
    {
        do
        {
            again = false;
            var owner = Email;
            var (result, combined) = await account.BackUpAsync(Game!.Save);
            if (owner is null || Email != owner) return; // logged out while waiting

            Backup = result;
            if (combined is not null)
            {
                // Merge again, in case a habit was ticked while we were waiting.
                // The server goes first, so it wins when both are equally new.
                Game = new Game(SaveMerger.Merge(combined, Game.Save));
                await store.SaveAsync(Game.Save);
            }

            Redraw();
        } while (again);
    }

    // ---- Accounts ----

    // Call this after the server has said yes. A guest's cat joins the account.
    public async Task LoggedInAsync(string email)
    {
        await store.SaveEmailAsync(email);
        Email = email;
        Backup = Backup.NotYet;
        Notice = "";
        await BackUpAsync();
    }

    // Gives back false, and stays logged in, when something is not backed up yet.
    public async Task<bool> LogOutAsync(bool evenIfNotBackedUp = false)
    {
        if (!evenIfNotBackedUp)
        {
            await BackUpAsync();
            if (Backup != Backup.Saved) return false;
        }

        var name = HasCat ? Game!.CatName : "Your cat";
        await account.LogOutAsync();
        await ForgetAsync($"You are logged out. {name} will be here when you get back.");
        return true;
    }

    // Empties this device, so the next person doesn't get this cat.
    public async Task ForgetAsync(string notice)
    {
        Email = null;
        Backup = Backup.NotYet;
        Notice = notice;
        await store.ClearAsync();
        Game = new Game(SaveFile.New());
        Redraw();
    }
}
