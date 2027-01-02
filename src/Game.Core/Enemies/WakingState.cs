using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Coming out of its disguise; committed, it just finishes.</summary>
internal sealed class WakingState(ITargetLookup targets) : CreatureState(targets)
{
    public override BrainState Kind => BrainState.Waking;
    public override CrowdMovePriority CrowdMovePriority => CrowdMovePriority.Busy;

    public override void Tick(Entity creature)
    {
        if (WorldState.BrainOf(creature).Cooldown == 0) Become(creature, BrainState.Approach);
    }
}
