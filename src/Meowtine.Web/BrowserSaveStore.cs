using System.Text.Json;
using Meowtine.Core;
using Microsoft.JSInterop;

namespace Meowtine.Web;

// Keeps the ISaveStore promise by using the browser's storage.
public class BrowserSaveStore(IJSRuntime js) : ISaveStore
{
    public async Task<SaveFile?> LoadAsync()
    {
        var text = await js.InvokeAsync<string?>("meowtineSave.read");
        return text is null ? null : JsonSerializer.Deserialize<SaveFile>(text);
    }

    public async Task SaveAsync(SaveFile save) =>
        await js.InvokeVoidAsync("meowtineSave.write", JsonSerializer.Serialize(save));

    public async Task<string?> LoadEmailAsync() => await js.InvokeAsync<string?>("meowtineSave.readEmail");

    public async Task SaveEmailAsync(string email) => await js.InvokeVoidAsync("meowtineSave.writeEmail", email);

    public async Task ClearAsync() => await js.InvokeVoidAsync("meowtineSave.clear");
}
