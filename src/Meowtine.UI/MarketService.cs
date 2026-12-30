using System.Net.Http.Json;
using System.Text.Json;
using Meowtine.Core;

namespace Meowtine.UI;

// Asks the server about buying fish. Nothing back means it did not work.
public class MarketService(HttpClient http)
{
    public Task<MarketInfo?> InfoAsync() =>
        TryAsync(() => http.GetFromJsonAsync<MarketInfo>("api/market"));

    public Task<Checkout?> StartAsync(FishPack pack) => TryAsync(async () =>
    {
        var response = await http.PostAsJsonAsync("api/market/orders", new { packId = pack.Id });
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Checkout>() : null;
    });

    public Task<OrderInfo?> OrderAsync(Guid id) =>
        TryAsync(() => http.GetFromJsonAsync<OrderInfo>($"api/market/orders/{id}"));

    public async Task<bool> TestPayAsync(Guid id) => await TryAsync(async () =>
        (await http.PostAsync($"api/market/orders/{id}/test-pay", null)).IsSuccessStatusCode ? "paid" : null) is not null;

    private static async Task<T?> TryAsync<T>(Func<Task<T?>> ask) where T : class
    {
        try
        {
            return await ask();
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }
}
