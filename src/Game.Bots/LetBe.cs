using Game.Core.Entities;
using System.Collections.Generic;
using Game.Core;

namespace Game.Bots;

/// <summary>
/// Targets the game has refused an order for; they are left alone for a while, or the bot would ask for ever. A chest that would not open
/// is kept apart from a creature that would not be struck: a sleeping Coffer refuses the one as it wakes, and has to be fought.
/// </summary>
internal sealed class LetBe
{
    /// <summary>5 s: long enough to do something else, short enough to try again once things have moved.</summary>
    const int Ticks = 5 * GameConfig.TickRate;

    readonly Dictionary<EntityId, int> _leftAloneUntilTick = new();
    readonly Dictionary<EntityId, int> _refusedUntilTickByChestId = new();

    public void Refused(Command command, int tick)
    {
        if (command is OpenChest open)
        {
            _refusedUntilTickByChestId[open.ChestId] = tick + Ticks;
            return;
        }
        EntityId? target = command switch
        {
            Attack attack => attack.TargetId,
            InstantCast cast => cast.TargetId,
            _ => null,
        };
        if (target is EntityId id) _leftAloneUntilTick[id] = tick + Ticks;
    }

    public bool IsStrikeRecentlyRefused(EntityId creatureId, int tick) => _leftAloneUntilTick.TryGetValue(creatureId, out int until) && tick < until;

    public bool IsChestOpenRecentlyRefused(EntityId chestId, int tick) => _refusedUntilTickByChestId.TryGetValue(chestId, out int until) && tick < until;
}
