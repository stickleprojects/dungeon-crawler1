using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>The warned attack the behaviours share: the wind-up, and the blow that follows one.</summary>
internal sealed class Blows(WorldState state, EventLog events, Damage damage)
{
    /// <summary>It stops and fixes its facing; from now on it does not turn.</summary>
    public void StartWindUp(Entity creature, Entity target)
    {
        WorldState.WalkerOf(creature).Stop();
        creature.Face(target.Pos);
        WorldState.BrainOf(creature).Become(BrainState.WindUp);
        WorldState.BrainOf(creature).StartCooldown(WorldState.StatBlockOf(creature).AttackCooldown);
        events.Emit(EventKind.EnemyWindUp, creature.Id, target.Id, creature.Pos, 0);
    }

    /// <summary>Hurts the target only if it is still in reach and in front.</summary>
    public void Strike(Entity creature, Entity target)
    {
        var type = WorldState.StatBlockOf(creature);
        if (!state.Map.InReach(creature.Pos, target.Pos, type.AttackRange) || !creature.IsFacing(target.Pos, type.StrikeHalfAngle)) return;
        damage.Deal(target, type.DamageMin + state.Rng.NextInt(0, type.DamageSpread), creature.Id);
    }
}
