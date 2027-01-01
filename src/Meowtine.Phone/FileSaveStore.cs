using System.Text.Json;
using Meowtine.Core;

namespace Meowtine.Phone;

// Keeps the ISaveStore promise with two files in the app's own folder.
// Other apps can't read them, and deleting the app deletes them.
public class FileSaveStore(LoginKeeper login) : ISaveStore
{
    private readonly string saveFile = Path.Combine(FileSystem.AppDataDirectory, "save.json");
    private readonly string emailFile = Path.Combine(FileSystem.AppDataDirectory, "email.txt");

    public Task<SaveFile?> LoadAsync()
    {
        var text = Read(saveFile);
        return Task.FromResult(text is null ? null : JsonSerializer.Deserialize<SaveFile>(text));
    }

    public Task SaveAsync(SaveFile save)
    {
        Write(saveFile, JsonSerializer.Serialize(save));
        return Task.CompletedTask;
    }

    public Task<string?> LoadEmailAsync()
    {
        var email = Read(emailFile);
        if (email is null) login.Forget(); // iPhones keep the safe when an app is deleted and put back
        return Task.FromResult(email);
    }

    public Task SaveEmailAsync(string email)
    {
        Write(emailFile, email);
        return Task.CompletedTask;
    }

    public Task ClearAsync()
    {
        login.Forget();
        File.Delete(saveFile);
        File.Delete(emailFile);
        return Task.CompletedTask;
    }

    private static string? Read(string file) => File.Exists(file) ? File.ReadAllText(file) : null;

    // Writes a copy first, then swaps it in. If the phone dies halfway, the old save is still whole.
    private static void Write(string file, string text)
    {
        File.WriteAllText(file + ".new", text);
        File.Move(file + ".new", file, overwrite: true);
    }
}
