using System.Collections.Generic;
using Game.Core;

namespace Game.Bots;

/// <summary>Targets the game has refused an order for; they are left alone for a while, or the bot would ask for ever.</summary>
internal sealed class LetBe
{
    /// <summary>5 s: long enough to do something else, short enough to try again once things have moved.</summary>
    const int Ticks = 5 * GameConfig.TickRate;

    readonly Dictionary<int, int> _until = new();

    public void Refused(Command command, int tick)
    {
        int? target = command switch
        {
            Attack attack => attack.TargetId,
            InstantCast cast => cast.TargetId,
            OpenChest open => open.ChestId,
            _ => null,
        };
        if (target is int id) _until[id] = tick + Ticks;
    }

    public bool Holds(int id, int tick) => _until.TryGetValue(id, out int until) && tick < until;
}
