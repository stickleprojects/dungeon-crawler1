using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Client.Rendering.Lighting;
using Game.Core.Entities;

namespace Game.Client;

/// <summary>
/// Holds the running <see cref="World"/> and what the renderer needs from one tick to the next: the previous tick's positions (for
/// interpolation), recent impacts (for their light and burst) and the screenshot clock across restarts. It steps the world and
/// forwards each event. The world can be replaced in the middle of a step (a restart inside the hook), so nothing outside holds on to
/// <see cref="World"/> across a call that can step.
/// </summary>
public sealed class WorldSession
{
    // Ticks an impact is kept: at least the longest effect that reads it (the 8-tick light, the 6-tick burst).
    public const int ImpactRetentionTicks = 10;
    // Two entities further apart than this squared distance (2 units) between ticks teleported; they are not interpolated.
    public const float TeleportDistanceSquaredUnits = 4f;

    readonly Func<World> _newWorld;
    readonly bool _smooth;
    readonly Action<WorldEvent> _onEvent;
    readonly TextWriter? _eventLog;
    readonly Dictionary<EntityId, Vec3> _previousPositions = new();
    readonly List<Impact> _impacts = new();
    readonly List<WorldEvent> _stepEvents = new();
    int _clockOffset;

    /// <param name="newWorld">Makes a fresh world; called now and on every restart.</param>
    /// <param name="smooth">When true entities are drawn between their previous and current tick position.</param>
    /// <param name="onEvent">Called for each event as it is drained, before the event line is written.</param>
    /// <param name="eventLog">Where the EVENT line goes; null when events are not logged (every run but a screenshot run).</param>
    public WorldSession(Func<World> newWorld, bool smooth, Action<WorldEvent> onEvent, TextWriter? eventLog)
    {
        _newWorld = newWorld;
        _smooth = smooth;
        _onEvent = onEvent;
        _eventLog = eventLog;
        World = newWorld();
    }

    public World World { get; private set; }

    /// <summary>Ticks stepped by this session since it was made, restarts included. A recorder takes the difference between two frames.</summary>
    public int StepCount { get; private set; }

    public IReadOnlyList<Impact> Impacts => _impacts;

    /// <summary>What happened in the last step.</summary>
    public IReadOnlyList<WorldEvent> StepEvents => _stepEvents;

    /// <summary>Screenshot clock: world ticks plus the ticks of earlier worlds, so a play script and --ticks keep counting across a restart.</summary>
    public int ShotClock => World.TickCount + _clockOffset;

    /// <summary>
    /// One tick. <paramref name="beforeTick"/> submits this tick's commands and may call <see cref="Restart"/>: the world is read again
    /// afterwards, so the restarted world is the one that is ticked.
    /// </summary>
    public void Step(Action beforeTick)
    {
        beforeTick();
        _previousPositions.Clear();
        _stepEvents.Clear();
        StepCount++;
        foreach (var entity in World.Entities) _previousPositions[entity.Id] = entity.Pos;
        World.Tick();
        foreach (var worldEvent in World.DrainEvents()) HandleEvent(worldEvent);
        _impacts.RemoveAll(impact => World.TickCount - impact.Tick > ImpactRetentionTicks);
    }

    /// <summary>A fresh world; the old world's ticks are added to the clock so the screenshot clock keeps counting.</summary>
    public void Restart()
    {
        _clockOffset += World.TickCount;
        World = _newWorld();
        _impacts.Clear();
        _previousPositions.Clear();
    }

    /// <summary>A fresh world stepped up to <paramref name="tick"/> (tune mode jumps). The clock offset is left alone.</summary>
    public void Rebuild(int tick, Action beforeTick)
    {
        World = _newWorld();
        _impacts.Clear();
        _previousPositions.Clear();
        while (World.TickCount < tick) Step(beforeTick);
    }

    /// <summary>Where an entity is drawn: between its previous and current tick position when smooth, else its tick position.</summary>
    public Vec3 RenderPos(Entity entity, float alpha)
    {
        if (!_smooth || !_previousPositions.TryGetValue(entity.Id, out var previous)) return entity.Pos;
        var current = entity.Pos;
        float dx = current.X - previous.X;
        float dz = current.Z - previous.Z;
        if (dx * dx + dz * dz > TeleportDistanceSquaredUnits) return current; // a jump (teleport), not a walk
        return new Vec3(previous.X + dx * alpha, previous.Y + (current.Y - previous.Y) * alpha, previous.Z + dz * alpha);
    }

    void HandleEvent(WorldEvent worldEvent)
    {
        _onEvent(worldEvent);
        _stepEvents.Add(worldEvent);
        _eventLog?.WriteLine($"EVENT t={worldEvent.Tick} {worldEvent.Kind} e={worldEvent.EntityId} amount={worldEvent.Amount} pos=({worldEvent.Pos.X:F1},{worldEvent.Pos.Y:F1},{worldEvent.Pos.Z:F1})");
        // An enemy's burst looks like a ball of fire landing.
        if (worldEvent.Kind is not (EventKind.FireballLanded or EventKind.FireballHitWall or EventKind.Burst)) return;
        _impacts.Add(new Impact(worldEvent.Pos, worldEvent.Tick, worldEvent.Kind == EventKind.FireballHitWall));
    }
}
