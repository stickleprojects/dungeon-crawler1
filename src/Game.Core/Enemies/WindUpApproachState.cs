using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Walks up to its target and, in reach with its cooldown over, winds up.</summary>
internal class WindUpApproachState(ITargetLookup targets, WorldState state, Crowd crowd, Blows blows) : ApproachState(targets)
{
    protected override void Advance(Entity creature, Entity target)
    {
        if (!state.Map.InReach(creature.Pos, target.Pos, WorldState.StatBlockOf(creature).AttackRange)) crowd.Approach(creature, target.Pos);
        else if (WorldState.BrainOf(creature).Cooldown == 0) blows.StartWindUp(creature, target);
    }
}
