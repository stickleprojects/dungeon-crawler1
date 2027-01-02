using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>How an enemy becomes aware of its target: it notices it, or wakes from its disguise.</summary>
internal sealed class Awareness(WorldState state, EventLog events)
{
    /// <summary>The target is near enough and no wall, however low, hides it. Only for one not yet awake: a chase does not end out of sight.</summary>
    public bool Notices(Entity creature, Entity target) =>
        state.Map.InReach(creature.Pos, target.Pos, WorldState.StatBlockOf(creature).AggroRange);

    public void Wake(Entity creature, Entity target)
    {
        var brain = WorldState.BrainOf(creature);
        brain.Become(BrainState.Waking);
        brain.StartCooldown(HopApproachState.GaitOf(creature).WakeTicks);
        creature.Face(target.Pos);
        events.Emit(EventKind.EnemyWoke, creature.Id, target.Id, creature.Pos, 0);
    }
}
