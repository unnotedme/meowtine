namespace Meowtine.Core;

// A promise: "anything that calls itself a save store can do these things".
// The browser and the phone each keep that promise in their own way.
public interface ISaveStore
{
    Task<SaveFile?> LoadAsync();
    Task SaveAsync(SaveFile save);

    // Who is logged in on this device. Nothing means a guest.
    Task<string?> LoadEmailAsync();
    Task SaveEmailAsync(string email);

    // Forgets the save and the email. Used when logging out.
    Task ClearAsync();
}
