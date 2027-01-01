using Meowtine.Core;
using Meowtine.UI;
using Meowtine.Web;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// "When something asks for an ISaveStore, hand it a BrowserSaveStore."
builder.Services.AddScoped<ISaveStore, BrowserSaveStore>();
builder.Services.AddScoped<GameState>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<MarketService>();
builder.Services.AddSingleton(new Device(IsPhone: false));
builder.Services.AddScoped<IReminders, NoReminders>();
builder.Services.AddScoped<ReminderKeeper>();

// Talks to the server that this page came from.
builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
    Timeout = TimeSpan.FromSeconds(30),
});

await builder.Build().RunAsync();
