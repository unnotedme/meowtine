using Meowtine.Core;

namespace Meowtine.Core.Tests;

public class RoomAndWeekTests
{
    private static readonly DateOnly Monday = new(2027, 1, 4);

    private static Item Get(string id) => Catalog.Items.Single(i => i.Id == id);

    private static Game NewGame(int extraFish = 0)
    {
        var game = new Game(SaveFile.New());
        game.Save.Ledger.Add(new LedgerRow("gift", "test", extraFish, DateTimeOffset.UtcNow));
        return game;
    }

    [Fact]
    public void A_new_room_has_only_wallpaper_and_a_bare_cat()
    {
        var game = NewGame();

        Assert.Equal(["dots"], game.RoomItems);
        Assert.Empty(game.Wearing);
        Assert.Equal(["dots"], Catalog.Decor.Where(game.Owns).Select(i => i.Id));
    }

    [Theory]
    [InlineData("post")]
    [InlineData("lime")]
    public void Room_items_can_be_taken_away_and_put_back(string id)
    {
        var game = NewGame(extraFish: 30);
        game.Buy(Get(id));

        game.PutOn(Get(id));
        Assert.DoesNotContain(id, game.RoomItems);

        game.PutOn(Get(id));
        Assert.Contains(id, game.RoomItems);
    }

    [Fact]
    public void Wallpaper_cannot_be_removed()
    {
        var game = NewGame();

        game.PutOn(Get("dots"));

        Assert.Contains("dots", game.RoomItems);
    }

    [Fact]
    public void Things_you_do_not_own_never_show()
    {
        var game = NewGame();
        game.Save.Equipped.Add(new EquippedItem { Slot = "left", ItemId = "post" });

        Assert.DoesNotContain("post", game.RoomItems);
    }

    [Fact]
    public void Buying_a_room_item_replaces_the_old_one_but_keeps_it()
    {
        var game = NewGame(extraFish: 30);

        Assert.True(game.Buy(Get("clouds")));

        Assert.Contains("clouds", game.RoomItems);
        Assert.DoesNotContain("dots", game.RoomItems);
        Assert.True(game.Owns(Get("dots")));
        Assert.Equal(25, game.Fish);
    }

    [Fact]
    public void Every_item_has_its_own_id_and_a_known_slot()
    {
        var slots = Catalog.CatSlots.Concat(Catalog.RoomSlots).Select(s => s.Id).ToList();

        Assert.Equal(Catalog.Items.Count, Catalog.Items.DistinctBy(i => i.Id).Count());
        Assert.All(Catalog.Items, i => Assert.Contains(i.Slot, slots));
    }

    [Fact]
    public void Only_missed_days_since_the_start_are_naps()
    {
        var game = NewGame();
        game.SaveHabit(null, "Read", Days.Every ^ Days.Thu, napping: false);
        var habit = game.Habits.Single();
        habit.StartedOn = Monday.AddDays(1);          // Tuesday
        game.Toggle(habit.Id, Monday.AddDays(2));     // Wednesday
        var friday = Monday.AddDays(4);

        var week = Enumerable.Range(0, 7).Select(i => game.MarkFor(habit, Monday.AddDays(i), friday));

        Assert.Equal(
            [DayMark.Blank, DayMark.Nap, DayMark.Paw, DayMark.Blank, DayMark.Blank, DayMark.Blank, DayMark.Blank],
            week);
    }

    [Fact]
    public void The_week_starts_on_monday()
    {
        for (var i = 0; i < 7; i++) Assert.Equal(Monday, DaysHelper.MondayOf(Monday.AddDays(i)));
    }

    [Fact]
    public void The_glitch_cat_cannot_be_chosen_early()
    {
        var game = NewGame();
        game.ChooseCat("tabby", "Biscuit");

        game.ChooseCat("glitch", "Zip");

        Assert.Equal("tabby", game.Save.ActiveBreed);
    }

    [Fact]
    public void A_day_without_habits_is_not_all_done()
    {
        Assert.False(NewGame().AllDoneOn(Monday));
    }
}
