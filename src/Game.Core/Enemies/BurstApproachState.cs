using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Drifts up to its target and lights its fuse once in reach.</summary>
internal sealed class BurstApproachState(ITargetLookup targets, WorldState state, Crowd crowd, Blows blows) : ApproachState(targets)
{
    protected override void Advance(Entity creature, Entity target)
    {
        if (state.Map.InReach(creature.Pos, target.Pos, WorldState.StatBlockOf(creature).AttackRange)) blows.StartWindUp(creature, target);
        else crowd.Approach(creature, target.Pos);
    }
}
