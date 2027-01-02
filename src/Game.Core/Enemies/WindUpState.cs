using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Warning before an attack. The attack cooldown runs from the start of the wind-up, so it also times the attack.</summary>
internal abstract class WindUpState(ITargetLookup targets) : CreatureState(targets)
{
    public override BrainState Kind => BrainState.WindUp;
    public override CrowdMovePriority CrowdMovePriority => CrowdMovePriority.Busy;

    public override void Tick(Entity creature)
    {
        if (!TryGetTarget(creature, out var target)) Become(creature, BrainState.Idle);
        else if (!IsTimeUp(creature)) TrackTarget(creature, target);
        else ReleaseAttack(creature, target);
    }

    /// <summary>The warning has lasted its ticks.</summary>
    protected virtual bool IsTimeUp(Entity creature)
    {
        var type = WorldState.StatBlockOf(creature);
        return WorldState.BrainOf(creature).Cooldown <= type.AttackCooldown - type.WindUpTicks;
    }

    /// <summary>A tick of the warning; by default it does not turn.</summary>
    protected virtual void TrackTarget(Entity creature, Entity target) { }

    /// <summary>The attack, and what it does next.</summary>
    protected abstract void ReleaseAttack(Entity creature, Entity target);
}
