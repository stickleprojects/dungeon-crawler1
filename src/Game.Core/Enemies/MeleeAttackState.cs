using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Strikes its target without warning, each time its cooldown is over.</summary>
internal sealed class MeleeAttackState(ITargetLookup targets, WorldState state, EventLog events, Damage damage) : CreatureState(targets)
{
    public override BrainState Kind => BrainState.Attack;
    public override CrowdMovePriority CrowdMovePriority => CrowdMovePriority.Busy;

    public override void Tick(Entity creature)
    {
        if (!TryGetTarget(creature, out var target)) { Become(creature, BrainState.Idle); return; }

        var type = WorldState.StatBlockOf(creature);
        if (!state.Map.InReach(creature.Pos, target.Pos, type.LeashRange)) { Become(creature, BrainState.Approach); return; }
        creature.Face(target.Pos);
        var brain = WorldState.BrainOf(creature);
        if (brain.Cooldown > 0) return;
        int dmg = type.DamageMin + state.Rng.NextInt(0, type.DamageSpread);
        events.Emit(EventKind.EnemyAttack, creature.Id, target.Id, target.Pos, dmg);
        damage.Deal(target, dmg, creature.Id);
        brain.StartCooldown(type.AttackCooldown);
    }
}
