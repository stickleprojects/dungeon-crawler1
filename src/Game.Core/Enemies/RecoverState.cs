using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Stands out the rest of its cooldown after a blow.</summary>
internal class RecoverState(ITargetLookup targets) : CreatureState(targets)
{
    public override BrainState Kind => BrainState.Recover;
    public override CrowdMovePriority CrowdMovePriority => CrowdMovePriority.Busy;

    public override void Tick(Entity creature)
    {
        if (WorldState.BrainOf(creature).Cooldown == 0) Become(creature, BrainState.Approach);
    }
}
