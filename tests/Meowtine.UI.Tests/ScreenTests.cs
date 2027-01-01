using System.Net;
using System.Text.Json;
using Bunit;
using Meowtine.Core;
using Meowtine.UI;
using Meowtine.UI.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Meowtine.UI.Tests;

public class ScreenTests : BunitContext
{
    // Pretends to be the browser's storage. It keeps text, like the real one.
    private class MemoryStore : ISaveStore
    {
        private string? text, email;
        public Task<SaveFile?> LoadAsync() =>
            Task.FromResult(text is null ? null : JsonSerializer.Deserialize<SaveFile>(text));
        public Task SaveAsync(SaveFile save) { text = JsonSerializer.Serialize(save); return Task.CompletedTask; }
        public Task<string?> LoadEmailAsync() => Task.FromResult(email);
        public Task SaveEmailAsync(string value) { email = value; return Task.CompletedTask; }
        public Task ClearAsync() { text = email = null; return Task.CompletedTask; }
    }

    // Pretends to be the server. Tests choose what it answers.
    private class FakeServer : HttpMessageHandler
    {
        public Func<string, HttpStatusCode?> Answer = _ => HttpStatusCode.OK;   // nothing means offline
        public List<string> Asked = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            var path = request.RequestUri!.AbsolutePath;
            Asked.Add(path);
            if (Answer(path) is not { } status) throw new HttpRequestException("offline");

            // Backup sends the same save back.
            var body = path == "/api/save" ? await request.Content!.ReadAsStringAsync(stop) : "";
            return new HttpResponseMessage(status) { Content = new StringContent(body, null, "application/json") };
        }
    }

    // Pretends to be the phone, and remembers what it was asked to send.
    private class FakePhone : IReminders
    {
        public ReminderPermission Answer = ReminderPermission.Allowed, Now = ReminderPermission.NotAsked;
        public IReadOnlyList<Reminder> Waiting = [];

        public Task<ReminderPermission> PermissionAsync() => Task.FromResult(Now);
        public Task<ReminderPermission> AskAsync() => Task.FromResult(Now = Answer);
        public Task ReplaceAsync(IReadOnlyList<Reminder> reminders) { Waiting = reminders; return Task.CompletedTask; }
        public Task OpenSettingsAsync() => Task.CompletedTask;
    }

    private readonly FakePhone phone = new();
    private Device device = new(IsPhone: false);
    private readonly MemoryStore store = new();
    private readonly FakeServer server = new();
    private readonly GameState state;

    public ScreenTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ISaveStore>(store);
        Services.AddSingleton(new HttpClient(server) { BaseAddress = new Uri("http://meowtine.test/") });
        Services.AddSingleton<AccountService>();
        Services.AddSingleton<GameState>();
        Services.AddSingleton<MarketService>();
        Services.AddTransient(_ => device);
        Services.AddSingleton<IReminders>(phone);
        Services.AddSingleton<ReminderKeeper>();
        state = Services.GetRequiredService<GameState>();
        state.LoadAsync().Wait();
    }

    private string Address => new Uri(Services.GetRequiredService<NavigationManager>().Uri).AbsolutePath;

    private Task Adopt(params string[] habits) => state.DoAsync(game =>
    {
        game.ChooseCat("tabby", "Biscuit");
        foreach (var name in habits) game.SaveHabit(null, name, Days.Every, false);
    });

    [Fact]
    public async Task First_steps_adopt_a_cat_and_save_the_habits()
    {
        var page = Render<Welcome>();
        page.Find("button.tx").Click(); // try it without an account
        page.FindAll("button.tile").First(b => b.TextContent.Contains("Tuxedo")).Click();
        page.Find("form").Submit();
        page.Find("#cat-name").Input("Mr Bean");
        page.Find("form").Submit();
        page.Find("form").Submit();

        Assert.Contains("Mr Bean has moved in", page.Markup);
        var saved = (await store.LoadAsync())!;
        Assert.Equal("tuxedo", saved.ActiveBreed);
        Assert.Equal(["Drink water", "Walk outside"], saved.Habits.Select(h => h.Name));
    }

    [Fact]
    public async Task Finishing_the_last_habit_opens_the_celebration_once()
    {
        await Adopt("Drink water", "Read");
        var page = Render<Home>();

        page.FindAll("button.hb")[0].Click();
        Assert.Equal("/", Address);
        page.FindAll("button.hb")[0].Click();
        Assert.Equal("/done", Address);

        Services.GetRequiredService<NavigationManager>().NavigateTo("/");
        page.FindAll("button.hb")[0].Click(); // untick
        page.FindAll("button.hb")[0].Click(); // tick again
        Assert.Equal("/", Address);
        Assert.Equal(25, state.Game!.Fish);
    }

    [Fact]
    public async Task Editing_a_habit_is_kept()
    {
        await Adopt("Read");
        var id = state.Game!.Habits.Single().Id;
        var form = Render<HabitForm>(p => p.Add(f => f.Id, id));

        form.Find("#name").Input("Read 10 pages");
        form.FindAll("button.day")[6].Click(); // Sunday off
        form.Find("form").Submit();

        var habit = (await store.LoadAsync())!.Habits.Single();
        Assert.Equal("Read 10 pages", habit.Name);
        Assert.Equal(Days.Every ^ Days.Sun, habit.Days);
    }

    [Fact]
    public async Task After_a_refund_the_shop_says_how_many_fish_you_owe()
    {
        await Adopt("Read");
        Assert.DoesNotContain("below zero", Render<Shop>().Markup);

        await state.DoAsync(game => game.Save.Ledger.Add(
            new LedgerRow(MoneyBack.Reason, "order:1", -game.Fish - 35, DateTimeOffset.UtcNow)));

        Assert.Contains("You're 35 fish below zero", Render<Shop>().Markup);
    }

    [Fact]
    public async Task Trying_something_on_does_not_buy_it()
    {
        await Adopt();
        var shop = Render<Shop>();

        shop.FindAll("button.tile").First(b => b.TextContent.Contains("Bow tie")).Click();
        Assert.Equal(15, state.Game!.Fish);

        shop.Find(".ft button").Click();
        Assert.Equal(5, state.Game!.Fish);
        Assert.Contains("bowtie", state.Game!.Wearing);
    }

    [Fact]
    public async Task Another_tab_does_not_erase_this_one()
    {
        await Adopt("Read");
        var otherTab = new GameState(store, Services.GetRequiredService<AccountService>());
        await otherTab.LoadAsync();

        await state.DoAsync(game => game.SaveHabit(null, "From tab one", Days.Every, false));
        await otherTab.DoAsync(game => game.SaveHabit(null, "From tab two", Days.Every, false));

        Assert.Equal(3, (await store.LoadAsync())!.Habits.Count);
    }

    [Fact]
    public async Task A_guest_never_contacts_the_server()
    {
        await Adopt("Read");

        Assert.Empty(server.Asked);
    }

    [Fact]
    public async Task Creating_an_account_keeps_the_guests_cat()
    {
        await Adopt("Read");
        var page = Render<Register>();

        page.Find("#email").Input("me@example.com");
        page.Find("#password").Input("short");
        page.Find("form").Submit();
        Assert.Contains("You have 5", page.Markup);
        Assert.Empty(server.Asked);

        page.Find("#password").Input("long enough");
        page.Find("form").Submit();

        Assert.Equal("me@example.com", state.Email);
        Assert.Equal(Backup.Saved, state.Backup);
        Assert.Equal("Biscuit", state.Game!.CatName);
    }

    [Fact]
    public async Task Logging_out_empties_this_device()
    {
        await Adopt("Read");
        await state.LoggedInAsync("me@example.com");

        Assert.True(await state.LogOutAsync());

        Assert.Null(state.Email);
        Assert.False(state.HasCat);
        Assert.Null(await store.LoadAsync());
        Assert.Null(await store.LoadEmailAsync());
    }

    [Fact]
    public async Task Logging_out_offline_asks_first()
    {
        await Adopt("Read");
        await state.LoggedInAsync("me@example.com");
        server.Answer = _ => null;

        Assert.False(await state.LogOutAsync());

        Assert.Equal("me@example.com", state.Email);
        Assert.True(state.HasCat);
    }

    [Fact]
    public async Task Another_person_cannot_log_in_over_this_cat()
    {
        await Adopt("Read");
        await state.LoggedInAsync("me@example.com");
        server.Asked.Clear();
        var page = Render<Login>();

        page.Find("#email").Input("you@example.com");
        page.Find("#password").Input("long enough");
        page.Find("form").Submit();

        Assert.Contains("still has the cat of me@example.com", page.Markup);
        Assert.Empty(server.Asked);
    }

    [Fact]
    public async Task A_tab_left_open_does_not_bring_back_a_logged_out_cat()
    {
        await Adopt("Read");
        await state.LoggedInAsync("me@example.com");
        var otherTab = new GameState(store, Services.GetRequiredService<AccountService>());
        await otherTab.LoadAsync();

        await state.LogOutAsync();
        await otherTab.DoAsync(game => game.SaveHabit(null, "Late", Days.Every, false));

        Assert.False(otherTab.HasCat);
        Assert.Null(await store.LoadAsync());
    }

    // ---- Reminders, which only the phone app has ----

    private void UsePhone() => device = new Device(IsPhone: true);

    [Fact]
    public async Task First_steps_on_a_phone_set_the_reminder_time()
    {
        UsePhone();
        var page = Render<Welcome>();
        page.Find("button.tx").Click();
        page.Find("form").Submit();
        page.Find("#cat-name").Input("Biscuit");
        page.Find("form").Submit();
        page.Find("form").Submit();
        Assert.Contains("When should Biscuit check in?", page.Markup);
        Assert.Contains("ok so: drink water!!", page.Markup);
        Assert.Equal(ReminderPermission.NotAsked, phone.Now);

        page.FindAll("button.opt")[2].Click(); // evening
        page.Find("form").Submit();

        Assert.Contains("Biscuit has moved in", page.Markup);
        Assert.Equal(ReminderPermission.Allowed, phone.Now);
        Assert.All((await store.LoadAsync())!.Habits, h => Assert.Equal((true, new TimeOnly(18, 0)), (h.Remind, h.RemindAt)));
    }

    [Fact]
    public async Task Turning_on_a_reminder_asks_the_phone_and_then_waits()
    {
        UsePhone();
        await Adopt("Read");
        Services.GetRequiredService<ReminderKeeper>().Start();
        var form = Render<HabitForm>(p => p.Add(f => f.Id, state.Game!.Habits.Single().Id));

        form.Find("[aria-label='Remind me']").Click();
        form.Find("#time").Change("12:30:00");
        Assert.Equal(ReminderPermission.Allowed, phone.Now);
        Assert.Empty(phone.Waiting); // nothing changes until Save
        form.Find("form").Submit();

        Assert.InRange(phone.Waiting.Count, 6, 7); // six when it is already past 12:30 today
        Assert.All(phone.Waiting, r => Assert.Equal(("Biscuit", "Hey, it is time: read."), (r.From, r.Text)));
    }

    [Fact]
    public async Task When_the_phone_says_no_the_form_explains_how_to_fix_it()
    {
        UsePhone();
        phone.Answer = ReminderPermission.Refused;
        await Adopt("Read");
        var form = Render<HabitForm>();

        Assert.DoesNotContain("Notifications are off", form.Markup);
        form.Find("[aria-label='Remind me']").Click();

        Assert.Contains("Notifications are off for Meowtine", form.Markup);
    }

    [Fact]
    public async Task Quiet_hours_and_the_main_switch_stop_reminders()
    {
        UsePhone();
        await Adopt("Read");
        await state.DoAsync(game => game.SaveHabit(game.Habits[0].Id, "Read", Days.Every, false, true, new(22, 30)));
        Services.GetRequiredService<ReminderKeeper>().Start();
        Assert.NotEmpty(phone.Waiting);
        var page = Render<Reminders>();

        page.Find("#from").Change("22:00:00");
        Assert.Contains("10:30 PM is in quiet hours", page.Markup);
        Assert.Empty(phone.Waiting);

        page.Find("#from").Change("23:00:00");
        Assert.NotEmpty(phone.Waiting);
        page.Find("[aria-label='All reminders']").Click();
        Assert.Empty(phone.Waiting);
        Assert.Contains("Shh. I will stay quiet.", page.Markup);
    }

    [Fact]
    public async Task The_browser_has_no_reminders_and_the_phone_has_no_market()
    {
        await Adopt("Read");
        Assert.DoesNotContain("Remind me", Render<HabitForm>().Markup);
        Assert.Contains("/market", Render<Shop>().Markup);

        UsePhone();
        Assert.Contains("Remind me", Render<HabitForm>().Markup);
        Assert.DoesNotContain("/market", Render<Shop>().Markup);
        Render<Market>();
        Assert.Equal("/shop", Address);
    }
}
