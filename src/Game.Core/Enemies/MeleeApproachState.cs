using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Walks up until its target is in reach.</summary>
internal sealed class MeleeApproachState(ITargetLookup targets, WorldState state, Crowd crowd) : ApproachState(targets)
{
    protected override void Advance(Entity creature, Entity target)
    {
        if (state.Map.InReach(creature.Pos, target.Pos, WorldState.StatBlockOf(creature).AttackRange)) Become(creature, BrainState.Attack);
        else crowd.Approach(creature, target.Pos);
    }
}
