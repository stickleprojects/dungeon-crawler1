using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Core.Saves;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Saves;

public sealed class SaveSlotTests
{
    const string First = "first.tmj", Second = "second.tmj";

    static readonly DateTimeOffset _then = new(2027, 1, 1, 10, 0, 0, TimeSpan.FromHours(1));
    static readonly HeroState _newHero = HeroState.NewHero(TestBalance.Shipped);
    static readonly HeroState _hurt = HeroStateJson.Parse("""{"version":1,"hp":3}""", TestBalance.Shipped);

    static SaveSlot Slot(string level = First, Difficulty difficulty = Difficulty.Hard, int loopCount = 2) =>
        new(level, "FIRST", difficulty, loopCount, seed: 11, _then, new Dictionary<string, HeroState> { [First] = _newHero });

    // Breaks if a win loses what the slot keeps for the whole game, or a state of another level.
    [Fact]
    public void A_win_moves_to_the_level_reached_and_keeps_the_rest()
    {
        var later = _then.AddDays(1);
        var won = Slot().WithWin(Second, "SECOND", _hurt, later, replacesSavedState: true);
        Assert.Equal((Second, "SECOND", Difficulty.Hard, 2, 11UL, later),
            (won.LastLevelMapFile, won.LastLevelName, won.Difficulty, won.LoopCount, won.Seed, won.SavedAt));
        Assert.Equal(_newHero, won.HeroStatesByLevel[First]);
        Assert.Equal(_hurt, won.HeroStatesByLevel[Second]);
    }

    // Breaks if winning into a level again keeps the older state.
    [Fact]
    public void A_win_replaces_the_state_of_the_level_reached() =>
        Assert.Equal(_hurt, Slot().WithWin(First, "FIRST", _hurt, _then, replacesSavedState: true).HeroStatesByLevel[First]);

    // Breaks if keeping the older state loses it, or does not move the slot to the level reached.
    [Fact]
    public void A_win_that_keeps_saved_states_moves_on_with_the_older_one()
    {
        var later = _then.AddDays(1);
        var won = Slot(Second).WithWin(First, "FIRST", _hurt, later, replacesSavedState: false);
        Assert.Equal((First, later, _newHero), (won.LastLevelMapFile, won.SavedAt, won.HeroStatesByLevel[First]));
    }

    // Breaks if keeping saved states drops the state of a level that has none yet.
    [Fact]
    public void A_win_that_keeps_saved_states_still_saves_a_level_with_none() =>
        Assert.Equal(_hurt, Slot().WithWin(Second, "SECOND", _hurt, _then, replacesSavedState: false).HeroStatesByLevel[Second]);

    // Breaks if a win changes the slot it was made from.
    [Fact]
    public void A_win_leaves_the_slot_it_was_made_from_alone()
    {
        var slot = Slot();
        slot.WithWin(Second, "SECOND", _hurt, _then, replacesSavedState: true);
        Assert.Equal((First, 1), (slot.LastLevelMapFile, slot.HeroStatesByLevel.Count));
    }

    // Breaks if a slot that could not be played can be made, or the error blames another value.
    [Theory]
    [InlineData("", Difficulty.Easy, 0, "last_level_file")]
    [InlineData(First, (Difficulty)99, 0, "difficulty")]
    [InlineData(First, Difficulty.Easy, -1, "loop_count")]
    public void A_wrong_value_is_refused_by_name(string level, Difficulty difficulty, int loopCount, string property) =>
        Assert.Equal(property, Assert.Throws<InvalidSaveSlotException>(() => Slot(level, difficulty, loopCount)).Property);
}
