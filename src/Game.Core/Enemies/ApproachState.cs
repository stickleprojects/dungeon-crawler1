using Game.Core.Entities;
using Game.Core.Movement;

namespace Game.Core.Enemies;

/// <summary>Closing on its target; with no target it goes idle.</summary>
internal abstract class ApproachState(ITargetLookup targets) : CreatureState(targets)
{
    public override BrainState Kind => BrainState.Approach;
    public override CrowdMovePriority CrowdMovePriority => CrowdMovePriority.Walking;
    public override bool FollowsPath => true;

    public override void Tick(Entity creature)
    {
        if (TryGetTarget(creature, out var target)) Advance(creature, target);
        else Become(creature, BrainState.Idle);
    }

    /// <summary>One tick of closing on the target.</summary>
    protected abstract void Advance(Entity creature, Entity target);
}
