using Meowtine.Core;

namespace Meowtine.Core.Tests;

public class CatSwitchTests
{
    private static Game Player(int fish)
    {
        var game = new Game(new SaveFile());
        game.Save.Ledger.Add(new LedgerRow("gift", "test", fish, DateTimeOffset.UtcNow));
        game.ChooseCat("orange", "Biscuit");
        return game;
    }

    private static Game Copy(Game game) => new(SaveMerger.Merge(game.Save, game.Save));

    [Fact]
    public void The_first_cat_and_new_names_are_free()
    {
        var game = Player(20);

        Assert.True(game.ChooseCat("orange", "Toast"));

        Assert.Equal(20, game.Fish);
        Assert.Equal("Toast", game.CatName);
    }

    [Fact]
    public void Every_change_costs_fish_even_going_back()
    {
        var game = Player(45);

        Assert.True(game.ChooseCat("tabby", "Luna"));
        Assert.Equal(25, game.Fish);

        Assert.True(game.ChooseCat("orange", "Biscuit"));
        Assert.Equal(5, game.Fish);
    }

    [Fact]
    public void Too_few_fish_changes_nothing()
    {
        var game = Player(19);

        Assert.False(game.ChooseCat("tabby", "Luna"));

        Assert.Equal(19, game.Fish);
        Assert.Equal("orange", game.Save.ActiveBreed);
        Assert.Single(game.Save.Cats);
    }

    [Fact]
    public void Changing_a_setting_elsewhere_does_not_undo_a_paid_change()
    {
        var phone = Player(20);
        var laptop = Copy(phone);
        phone.ChooseCat("tabby", "Luna");
        laptop.ChangeDisplay(d => d.HighContrast = true); // newer, but still has the old cat

        var merged = SaveMerger.Merge(phone.Save, laptop.Save);

        Assert.Equal("tabby", merged.ActiveBreed);
        Assert.True(merged.Display.HighContrast);
    }

    [Fact]
    public void Spending_the_same_fish_on_two_devices_undoes_the_latest_change()
    {
        var phone = Player(20);
        var laptop = Copy(phone);
        phone.ChooseCat("tabby", "Luna");
        laptop.ChooseCat("tuxedo", "Max");

        var one = new Game(SaveMerger.Merge(phone.Save, laptop.Save));
        var two = new Game(SaveMerger.Merge(laptop.Save, phone.Save));

        Assert.Equal(0, one.Fish);
        Assert.Equal("tabby", one.Save.ActiveBreed);
        Assert.Equal(one.Save.ActiveBreed, two.Save.ActiveBreed);
    }
}
