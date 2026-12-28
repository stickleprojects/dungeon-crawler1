using System;
using System.Collections.Generic;

namespace Game.Bots;

/// <summary>Holds what was seen until the bot has had time to react to it: what goes in comes out this many ticks later.</summary>
public sealed class ReactionDelay<T>
{
    readonly Queue<T> _waiting = new();
    readonly int _ticks;

    public ReactionDelay(int ticks) =>
        _ticks = ticks >= 0 ? ticks : throw new ArgumentOutOfRangeException(nameof(ticks), ticks, "a delay must not be negative");

    /// <summary>Call once a tick. False while nothing is old enough to act on.</summary>
    public bool TryPass(T now, out T seen)
    {
        _waiting.Enqueue(now);
        if (_waiting.Count > _ticks)
        {
            seen = _waiting.Dequeue();
            return true;
        }
        seen = default!;
        return false;
    }
}
