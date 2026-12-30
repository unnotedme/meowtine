using Meowtine.Core;

namespace Meowtine.Core.Tests;

public class MoneyBackTests
{
    [Theory]
    [InlineData(0, false, 0)]
    [InlineData(299, false, 200)]    // all the money
    [InlineData(150, false, 100)]    // about half: 100.3 fish, rounded down
    [InlineData(1, false, 0)]        // less than one fish
    [InlineData(500, false, 200)]    // never more than were bought
    [InlineData(0, true, 200)]       // a dispute holds all of it
    [InlineData(150, true, 200)]
    public void Fish_go_back_with_the_money(long refunded, bool disputed, int expected) =>
        Assert.Equal(expected, new MoneyBack(refunded, disputed).FishFor(fish: 200, cents: 299));

    [Fact]
    public void After_a_refund_you_keep_your_cat_and_owe_the_fish()
    {
        var game = new Game(new SaveFile());
        game.ChooseCat("orange", "Biscuit");
        game.Save.Ledger.Add(new LedgerRow("pack", "order", 50, DateTimeOffset.UtcNow));
        game.ChooseCat("tabby", "Luna");
        game.Save.Ledger.Add(new LedgerRow(MoneyBack.Reason, "order:1", -50, DateTimeOffset.UtcNow));

        var merged = new Game(SaveMerger.Merge(game.Save, game.Save));

        Assert.Equal(-20, merged.Fish);
        Assert.Equal("tabby", merged.Save.ActiveBreed);
        Assert.False(merged.ChooseCat("orange", "Biscuit")); // nothing to spend yet
    }
}
