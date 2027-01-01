using Meowtine.Core;
using Meowtine.UI;

namespace Meowtine.Phone;

// Starts the phone app. Compare it with Program.cs in Meowtine.Web: the same screens and
// services, but a file instead of browser storage, and real reminders.
public static class MauiProgram
{
    // Your own Mac, which the iPhone simulator can reach.
    // After stage 6 this becomes the real address, starting with https://
    private const string Server = "http://localhost:5129/";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddMauiBlazorWebView();

        builder.Services.AddSingleton<LoginKeeper>();
        builder.Services.AddSingleton<ISaveStore, FileSaveStore>();
        builder.Services.AddSingleton<IReminders, PhoneReminders>();
        builder.Services.AddSingleton(new UI.Device(IsPhone: true));
        builder.Services.AddSingleton(services => new HttpClient(services.GetRequiredService<LoginKeeper>())
        {
            BaseAddress = new Uri(Server),
            Timeout = TimeSpan.FromSeconds(30),
        });

        builder.Services.AddScoped<GameState>();
        builder.Services.AddScoped<AccountService>();
        builder.Services.AddScoped<MarketService>();
        builder.Services.AddScoped<ReminderKeeper>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif
        return builder.Build();
    }
}
