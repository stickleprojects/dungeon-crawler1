using System;
using System.Collections.Generic;

namespace Game.Core.State;

/// <summary>What has happened since the client last asked, in the order it happened.</summary>
internal sealed class EventLog(Func<int> tick)
{
    readonly List<WorldEvent> _events = new();

    public void Emit(EventKind kind, int entityId, int otherId, Vec3 pos, int amount) =>
        _events.Add(new WorldEvent(tick(), kind, entityId, otherId, pos, amount));

    /// <summary>Hands over what has happened and forgets it.</summary>
    public List<WorldEvent> Drain()
    {
        var copy = new List<WorldEvent>(_events);
        _events.Clear();
        return copy;
    }
}
