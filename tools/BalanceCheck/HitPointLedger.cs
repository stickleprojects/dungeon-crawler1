using System;
using System.Collections.Generic;
using Game.Core.Entities;

namespace BalanceCheck;

/// <summary>
/// The hit points each creature has left, kept from the events a watcher reads, so that what a blow really took can be told: a damage
/// event carries what was dealt, which on the last blow is more than there was.
/// </summary>
public sealed class HitPointLedger
{
    readonly Dictionary<EntityId, int> _hitPointsLeftByCreature = new();

    /// <param name="tookLast">True for the blow that left it with none.</param>
    /// <returns>The hit points the blow took.</returns>
    public int ReduceHitPoints(Entity victim, int amount, out bool tookLast)
    {
        int before = _hitPointsLeftByCreature.GetValueOrDefault(victim.Id, victim.MaxHp);
        int lost = Math.Min(before, amount);
        _hitPointsLeftByCreature[victim.Id] = before - lost;
        tookLast = lost > 0 && lost == before;
        return lost;
    }

    public void RestoreHitPoints(Entity creature, int amount) =>
        _hitPointsLeftByCreature[creature.Id] = _hitPointsLeftByCreature.GetValueOrDefault(creature.Id, creature.MaxHp) + amount;
}
