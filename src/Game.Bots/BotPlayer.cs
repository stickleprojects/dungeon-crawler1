using System;
using Game.Core;
using Game.Core.Entities;

namespace Game.Bots;

/// <summary>One bot at the controls of one world: each tick it looks, takes its time to react, and sends what a player would.</summary>
public sealed class BotPlayer
{
    readonly World _world;
    readonly BotBrain _brain;
    readonly ReactionDelay<Sighting> _reaction;
    readonly KnownMap _known;
    readonly Action<World, Command, CommandResult>? _commandObserver;

    public BotPlayer(World world, BotSettings settings, Action<World, Command, CommandResult>? commandObserver = null)
    {
        _commandObserver = commandObserver;
        _world = world;
        _brain = new BotBrain(settings, world.Balance, world.Seed);
        _reaction = new ReactionDelay<Sighting>(settings.ReactionTicks);
        _known = new KnownMap(world.Map.Width, world.Map.Depth);
    }

    /// <summary>Call once before each tick. Returns the command it sent, or null.</summary>
    public Command? Act()
    {
        _known.Look(_world.Map, _world.Map.For(_world.Balance.HindrancesOf(EntityKind.Hero)), _world.Hero.Pos);
        var seen = _reaction.TryPass(Eyes.Look(_world), out var old) ? old : null;
        var command = _brain.Decide(Eyes.SelfOf(_world), seen, _known);
        if (command == null) return null;
        var result = _world.Submit(command);
        if (!result.Accepted) _brain.Refused(command, _world.TickCount);
        _commandObserver?.Invoke(_world, command, result);
        return command;
    }
}
