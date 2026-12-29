using System;
using System.Linq;
using Game.Core;
using Game.Core.Maps;
using Xunit;

namespace Game.Bots.Tests;

public class BotGameTests
{
    static BotSettings Regular => BotSettings.For(BotKind.Regular);

    static WorldSetup ChestAcrossARoom() =>
        Arena.Setup(Arena.Open(20, 20), Arena.At(3, 3), chests: [Arena.At(12, 12)], goal: 0);

    static WorldSetup ManyBanshees(ulong seed = 1) =>
        Arena.Setup(Arena.Open(20, 20), Arena.At(10, 10), seed: seed, enemies:
            Enumerable.Range(0, 12).Select(i => Arena.Banshee(8 + i % 4, i < 4 ? 8 : i < 8 ? 12 : 13)),
            chests: [Arena.At(18, 18)], goal: 0);

    // Breaks if opening the goal chest is not reported as won, with the time it took and the health left.
    [Fact]
    public void Opening_the_goal_chest_is_a_win()
    {
        var result = BotGame.Play(ChestAcrossARoom(), Regular);

        Assert.Equal(GameEnd.Won, result.End);
        Assert.InRange(result.Ticks, 1, 20 * GameConfig.TickRate);
        Assert.Equal(Arena.Balance.Hero.Hp, result.HeroHp);
    }

    // Breaks if a watcher misses a tick or an event, so that what is measured from outside is not the whole game.
    [Fact]
    public void A_watcher_is_told_of_every_tick_and_what_happened_in_it()
    {
        int ticks = 0, cleared = 0;

        var result = BotGame.Play(ChestAcrossARoom(), Regular, afterTick: (_, events) =>
        {
            ticks++;
            cleared += events.Count(happened => happened.Kind == EventKind.LevelCleared);
        });

        Assert.Equal((result.Ticks, 1), (ticks, cleared));
    }

    // Breaks if a command is not told to the watcher, or watching changes the game.
    [Fact]
    public void A_watcher_of_commands_is_told_what_was_answered_and_changes_nothing()
    {
        int accepted = 0;

        var watched = BotGame.Play(ManyBanshees(), Regular, afterCommand: (_, _, answer) => accepted += answer.Accepted ? 1 : 0);

        Assert.True(accepted > 0);
        Assert.Equal(BotGame.Play(ManyBanshees(), Regular), watched);
    }

    // Breaks if a death is reported as anything else.
    [Fact]
    public void A_hero_who_is_killed_has_died()
    {
        var result = BotGame.Play(ManyBanshees(), Regular);

        Assert.Equal(GameEnd.Died, result.End);
        Assert.Equal(0, result.HeroHp);
    }

    // Breaks if a game nobody can finish runs for ever, or is counted as a death. The chest is walled off.
    [Fact]
    public void A_game_that_cannot_be_finished_times_out_at_the_limit()
    {
        var map = TileMap.FromRows("...H...", "...H...", "...H...");
        var setup = Arena.Setup(map, Arena.At(1, 1), chests: [Arena.At(5, 1)], goal: 0);

        var result = BotGame.Play(setup, Regular, tickLimit: 100);

        Assert.Equal((GameEnd.TimedOut, 100), (result.End, result.Ticks));
    }

    // Breaks if the limit is no longer 10 minutes of game time.
    [Fact]
    public void The_limit_is_ten_minutes() => Assert.Equal(10 * 60 * GameConfig.TickRate, BotGame.TickLimit);

    // Breaks if anything but the setup and the settings decides a game: a clock, an unseeded random number, a shared static.
    [Fact]
    public void The_same_seed_plays_the_same_game()
    {
        var first = BotGame.Play(ManyBanshees(seed: 5), Regular);
        var again = BotGame.Play(ManyBanshees(seed: 5), Regular);

        Assert.Equal(first, again);
    }

    static int FirstOrderTick(int reaction)
    {
        var world = new World(ChestAcrossARoom());
        var player = new BotPlayer(world, Regular with { ReactionTicks = reaction });
        while (player.Act() is null) world.Tick();
        return world.TickCount;
    }

    // Breaks if the reaction time is ignored: what is in view from the start is acted on that much later.
    [Fact]
    public void A_bot_first_acts_after_its_reaction_time() => Assert.Equal(30, FirstOrderTick(30) - FirstOrderTick(0));

    // Breaks if the Beginner stands over a potion he is too healthy to drink: it would time out. The first chest drops it.
    [Fact]
    public void A_potion_he_cannot_drink_does_not_stop_the_beginner_winning()
    {
        var setup = Arena.Setup(Arena.Open(20, 20), Arena.At(3, 3), chests: [Arena.At(5, 3), Arena.At(12, 12)], goal: 1);

        var result = BotGame.Play(setup, BotSettings.For(BotKind.Beginner));

        Assert.Equal((GameEnd.Won, Arena.Balance.Hero.Hp), (result.End, result.HeroHp));
    }

    [Fact]
    public void A_tick_limit_below_one_is_refused_by_name()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => BotGame.Play(ChestAcrossARoom(), Regular, tickLimit: 0));

        Assert.Equal("tickLimit", error.ParamName);
    }
}
