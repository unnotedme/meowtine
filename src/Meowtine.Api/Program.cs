using Meowtine.Api;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---- Database ----

builder.Services.AddDbContext<AppDb>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Meowtine"))
    .UseSnakeCaseNamingConvention()); // UserId becomes user_id

builder.Services.AddScoped<SaveRepository>();
builder.Services.AddScoped<OrderRepository>();

// ---- Accounts ----

builder.Services.AddIdentityApiEndpoints<AppUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
}).AddEntityFrameworkStores<AppDb>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "meowtine";
    options.ExpireTimeSpan = TimeSpan.FromDays(60); // starts again each time you use the app
});

builder.Services.AddAuthorization();

// Keeps people logged in after the server restarts.
builder.Services.AddDataProtection().SetApplicationName("Meowtine").PersistKeysToDbContext<AppDb>();

// The "Check your email" screen says links work for 30 minutes.
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(30));

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton(StripeSetup.ChoosePayments(builder.Configuration));
    builder.Services.AddSingleton<DevMailbox>();
    builder.Services.AddSingleton<IEmailSender<AppUser>>(services => services.GetRequiredService<DevMailbox>());
}

var app = builder.Build();

// ---- Only while working on it ----

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.MapGet("/dev/emails", (DevMailbox mail) => Results.Content(mail.ToHtml(), "text/html; charset=utf-8"));

    // Bring the database up to date with the code.
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDb>().Database.MigrateAsync();
}

// ---- Addresses ----

app.MapStaticAssets(); // the app itself
app.MapAccount();
app.MapSave();
app.MapMarket();
if (app.Environment.IsDevelopment()) app.MapStripeWebhook();
app.Map("/api/{**anything}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
