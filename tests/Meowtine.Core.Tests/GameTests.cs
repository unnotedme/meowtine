using Meowtine.Core;

namespace Meowtine.Core.Tests;

public class GameTests
{
    private static readonly DateOnly Monday = new(2027, 1, 4);

    [Fact]
    public void New_player_starts_with_15_fish()
    {
        var game = NewGame();

        Assert.Equal(15, game.Fish);
    }

    [Fact]
    public void Ticking_a_habit_earns_5_fish()
    {
        var game = NewGame();
        var habit = game.Save.Habits[0];

        game.Toggle(habit.Id, Monday);

        Assert.True(game.IsDone(habit.Id, Monday));
        Assert.Equal(20, game.Fish);
    }

    [Fact]
    public void Ticking_twice_on_one_day_pays_once()
    {
        var game = NewGame();
        var habit = game.Save.Habits[0];

        game.Toggle(habit.Id, Monday); // tick
        game.Toggle(habit.Id, Monday); // untick
        game.Toggle(habit.Id, Monday); // tick again

        Assert.Equal(20, game.Fish);
    }

    [Fact]
    public void A_new_day_starts_unticked_and_pays_again()
    {
        var game = NewGame();
        var habit = game.Save.Habits[0];

        game.Toggle(habit.Id, Monday);
        var tuesday = Monday.AddDays(1);

        Assert.False(game.IsDone(habit.Id, tuesday));
        game.Toggle(habit.Id, tuesday);
        Assert.Equal(25, game.Fish);
    }

    private static Game NewGame()
    {
        var game = new Game(SaveFile.New());
        game.SaveHabit(null, "Drink water", Days.Every, napping: false);
        return game;
    }
}
