using System;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>How an enemy becomes aware of the hero: it notices him, wakes from its disguise, or is roused by being hurt.</summary>
internal sealed class Awareness(WorldState state, EventLog events)
{
    /// <summary>The hero is near enough and no wall, however low, hides him. Only for one not yet awake: a chase does not end out of sight.</summary>
    public bool Notices(Entity e, EnemyType type) => state.Map.InReach(e.Pos, state.Hero.Pos, type.AggroRange);

    public void Wake(Entity e)
    {
        var brain = WorldState.BrainOf(e);
        brain.Become(BrainState.Waking);
        brain.StartCooldown(HopOf(e, state.Balance.EnemyOf(e.Kind)).WakeTicks);
        e.Face(state.Hero.Pos);
        events.Emit(EventKind.EnemyWoke, e.Id, state.Hero.Id, e.Pos, 0);
    }

    /// <summary>Being hurt: a disguised one wakes, and an idle one that wakes when hurt comes for him.</summary>
    public void Rouse(Entity e)
    {
        if (e.IsDisguised) Wake(e);
        else if (e.IsEnemy && e.Brain?.State == BrainState.Idle && state.Balance.EnemyOf(e.Kind).WakesWhenHurt) e.Brain.Become(BrainState.Approach);
    }

    public static HopGait HopOf(Entity e, EnemyType type) => type.Hop ?? throw new InvalidOperationException($"enemy {e.Kind} has no hop");
}
