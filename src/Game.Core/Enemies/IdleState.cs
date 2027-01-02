using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Waits until it notices its target, or is hurt.</summary>
internal class IdleState(ITargetLookup targets, Awareness awareness) : CreatureState(targets)
{
    public override BrainState Kind => BrainState.Idle;
    public override CrowdMovePriority CrowdMovePriority => CrowdMovePriority.Idle;

    public override void Tick(Entity creature)
    {
        if (TryGetTarget(creature, out var target) && awareness.Notices(creature, target)) RespondToNotice(creature, target);
    }

    public override void ReactToBeingHurt(Entity creature)
    {
        if (WorldState.StatBlockOf(creature).WakesWhenHurt) Become(creature, BrainState.Approach);
    }

    protected virtual void RespondToNotice(Entity creature, Entity target) => Become(creature, BrainState.Approach);
}
