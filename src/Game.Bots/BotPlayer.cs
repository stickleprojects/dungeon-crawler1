using System;
using Game.Core;
using Game.Screenplay;

namespace Game.Bots;

/// <summary>One bot at the controls of one world: an actor who sees and commands it directly, and takes a turn each tick.</summary>
public sealed class BotPlayer
{
    readonly Actor _actor = new();
    readonly PlayTick _playTick;

    public BotPlayer(World world, BotSettings settings, Action<World, Command, CommandResult>? commandObserver = null)
    {
        _actor.Can(new SimulatedWorldView(world));
        _actor.Can(new DirectWorldInput(world, commandObserver));
        _playTick = new PlayTick(settings, world.Balance, world.Seed, world.Map.Width, world.Map.Depth);
    }

    /// <summary>Call once before each tick. Returns the command it sent, or null.</summary>
    public Command? Act()
    {
        _actor.AttemptsTo(_playTick);
        return _playTick.LastCommand;
    }
}
