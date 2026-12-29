using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Bots;

/// <summary>How a bot's game ended. A time out is kept apart from a death: a bot that is stuck is a fault, not a hard level.</summary>
public enum GameEnd { Won, Died, TimedOut }

/// <param name="Ticks">How long it took.</param>
/// <param name="HeroHp">The hit points the hero had left.</param>
public readonly record struct GameResult(GameEnd End, int Ticks, int HeroHp);

/// <summary>Plays one whole game with a bot. The same setup, seed and settings give the same game.</summary>
public static class BotGame
{
    /// <summary>10 minutes of game time (docs/plan-level1.md, section 4).</summary>
    public const int TickLimit = 10 * 60 * GameConfig.TickRate;

    /// <summary>The difficulty is the balance's (<see cref="WorldSetup.Balance"/>) and the seed the setup's.</summary>
    /// <param name="afterTick">Told the world and what happened after each tick, to watch a game from outside; it must only read.</param>
    /// <param name="afterCommand">Told each command the bot sent and what the world answered, before the tick; it must only read.</param>
    public static GameResult Play(WorldSetup setup, BotSettings settings, int tickLimit = TickLimit,
        Action<World, IReadOnlyList<WorldEvent>>? afterTick = null, Action<World, Command, CommandResult>? afterCommand = null)
    {
        if (tickLimit < 1) throw new ArgumentOutOfRangeException(nameof(tickLimit), tickLimit, "a game needs at least one tick");
        var world = new World(setup);
        var player = new BotPlayer(world, settings, afterCommand);
        while (world.Outcome == WorldOutcome.Playing && world.TickCount < tickLimit)
        {
            player.Act();
            world.Tick();
            var events = world.DrainEvents(); // nobody draws them
            afterTick?.Invoke(world, events);
        }
        var end = world.Outcome switch
        {
            WorldOutcome.LevelCleared => GameEnd.Won,
            WorldOutcome.HeroDead => GameEnd.Died,
            _ => GameEnd.TimedOut,
        };
        return new GameResult(end, world.TickCount, world.Hero.Hp);
    }
}
