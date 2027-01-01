using System;
using Game.Core;

namespace Game.Bots;

/// <summary>Sends commands straight to a simulated world, with no touch in between.</summary>
/// <param name="commandObserver">Told each command sent and what the world answered; it must only read.</param>
public sealed class DirectWorldInput(World world, Action<World, Command, CommandResult>? commandObserver = null) : IGameCommands
{
    readonly World _world = world;
    readonly Action<World, Command, CommandResult>? _commandObserver = commandObserver;

    public CommandResult Submit(Command command)
    {
        var result = _world.Submit(command);
        _commandObserver?.Invoke(_world, command, result);
        return result;
    }
}
