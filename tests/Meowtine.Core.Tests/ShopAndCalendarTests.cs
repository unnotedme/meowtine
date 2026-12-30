using Meowtine.Core;
namespace Meowtine.Core.Tests;
public class ShopAndCalendarTests
{
    static readonly DateOnly Monday = new(2027, 1, 4);
    static Item Get(string id) => Catalog.Items.First(i => i.Id == id);
    static Game G(Days d = Days.Every, bool nap = false) { var g = new Game(SaveFile.New()); g.SaveHabit(null, "x", d, nap); return g; }
    [Fact] public void Cannot_buy_without_fish() { var g = G(); Assert.False(g.Buy(Get("scarf"))); Assert.Equal(15, g.Fish); }
    [Fact] public void Buying_takes_fish_once_and_wears() { var g = G(); Assert.True(g.Buy(Get("bowtie"))); Assert.Equal(5, g.Fish); Assert.Contains("bowtie", g.Wearing); Assert.False(g.Buy(Get("bowtie"))); Assert.Equal(5, g.Fish); }
    [Fact] public void One_item_per_slot() { var g = G(); g.PutOn(Get("bell")); g.Buy(Get("tag")); Assert.Equal(["tag"], g.Wearing); g.PutOn(Get("tag")); Assert.Empty(g.Wearing); }
    [Fact] public void Napping_is_not_due() => Assert.Empty(G(nap: true).DueOn(Monday));
    [Fact] public void Days_match_calendar() { for (var i = 0; i < 7; i++) { var one = (Days)(1 << i); for (var j = 0; j < 7; j++) Assert.Equal(i == j, G(one).DueOn(Monday.AddDays(j)).Count == 1); } }
    [Fact] public void Deleted_is_not_due_and_keeps_fish() { var g = G(); var h = g.Save.Habits[0]; g.Toggle(h.Id, Monday); g.DeleteHabit(h.Id); Assert.Empty(g.DueOn(Monday)); Assert.Equal(20, g.Fish); }
    [Fact] public void Glitch_at_30() { var g = G(); var h = g.Save.Habits[0]; for (var i = 0; i < 30; i++) { Assert.False(g.GlitchUnlocked); g.Toggle(h.Id, Monday.AddDays(i)); } Assert.True(g.GlitchUnlocked); }
}
