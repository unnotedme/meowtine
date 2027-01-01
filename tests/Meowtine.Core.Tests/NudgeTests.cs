namespace Meowtine.Core.Tests;

public class NudgeTests
{
    [Theory]
    [InlineData("orange", "ok so: drink water!!")]
    [InlineData("calico", "Ahem. Drink water. I am waiting.")]
    [InlineData("glitch", "reminder.exe: drink water")]
    public void Each_cat_says_it_in_its_own_way(string breed, string expected) =>
        Assert.Equal(expected, Catalog.BreedById(breed).Remind("Drink water"));

    [Fact]
    public void Every_cat_can_remind_you() =>
        Assert.All(Catalog.Breeds, breed => Assert.Contains("{h}", breed.Nudge));
}
