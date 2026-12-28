using System;
using System.IO;
using Game.Core;
using Game.Client.Commands;
using Game.Client.Rendering.Sprites;
using Game.Client.Runs;

namespace Game.Client;

/// <summary>
/// Drives the world: each step takes the command source's input, and every event is passed on to the animation and the commands.
/// A restart also resets the animation, the step timing and the commands; a rebuild resets only the animation.
/// </summary>
internal sealed class Simulation
{
    readonly IAnimationState _animation;
    readonly StepCadence _cadence;
    readonly Action<WorldEvent, World>? _listener;
    CommandSource? _commands; // set by SetCommandSource: a command source is made from the session, so it cannot come first

    /// <param name="newWorld">Makes a fresh world; called now, on every restart and on every rebuild.</param>
    /// <param name="smooth">Entities are drawn between their previous and current tick position.</param>
    /// <param name="eventLog">Where the EVENT lines go; null when events are not logged.</param>
    /// <param name="listener">Also told each event, with the world it happened in: what is heard.</param>
    public Simulation(Func<World> newWorld, bool smooth, IAnimationState animation, StepCadence cadence, TextWriter? eventLog, Action<WorldEvent, World>? listener = null)
    {
        _listener = listener;
        _animation = animation;
        _cadence = cadence;
        Session = new WorldSession(newWorld, smooth, HandleWorldEvent, eventLog);
    }

    public WorldSession Session { get; }

    CommandSource Commands => _commands ?? throw new InvalidOperationException($"the simulation has no command source: call {nameof(SetCommandSource)} first");

    /// <summary>Names who drives the hero. Called once, before the first step.</summary>
    public void SetCommandSource(CommandSource commands)
    {
        if (_commands != null) throw new InvalidOperationException("the simulation already has a command source");
        _commands = commands;
    }

    /// <summary>One tick. The command source may call <see cref="Restart"/> while it submits; the new world is then the one ticked.</summary>
    public void Step() => Session.Step(Submit);

    /// <summary>A fresh world, with nothing remembered from the old one.</summary>
    public void Restart()
    {
        var commands = Commands; // before anything is reset, so that a missing source changes nothing
        Session.Restart();
        _animation.Reset();
        _cadence.ResetAccumulator();
        commands.Restart();
    }

    /// <summary>A new world stepped to the tick (tune mode). The animation is cleared first, so the rebuild's events are what it holds.</summary>
    public void RebuildTo(int tick)
    {
        _ = Commands; // before anything is replaced, so that a missing source changes nothing
        _animation.Reset();
        Session.Rebuild(tick, Submit);
    }

    // Not Commands.Submit itself: the source is read when the step runs, and a restart can happen inside it.
    void Submit() => Commands.Submit();

    void HandleWorldEvent(WorldEvent worldEvent)
    {
        _animation.OnEvent(worldEvent);
        Commands.OnWorldEvent(worldEvent);
        _listener?.Invoke(worldEvent, Session.World);
    }
}
