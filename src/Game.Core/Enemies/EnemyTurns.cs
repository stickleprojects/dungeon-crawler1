using System;
using System.Collections.Generic;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>The enemies' part of a tick: who wakes, who acts in what order, and by which behaviour.</summary>
internal sealed class EnemyTurns(WorldState state, Crowd crowd, BehaviourTable behaviours)
{
    /// <summary>
    /// Wakes the ambushers; then living enemies act in rank order (front first), each keeping its distance from those ahead; then leftover
    /// overlap is pushed out. Each action is to be run before the next is asked for.
    /// </summary>
    public IEnumerable<Action> TickActions()
    {
        yield return WakeAmbushers;
        var ranked = crowd.RankedEnemies(enemy => behaviours.For(enemy).StateFor(enemy));
        crowd.ClearAhead();
        foreach (var b in ranked)
            yield return () =>
            {
                if (!b.IsAlive) return; // a burst earlier in this tick can have killed it
                behaviours.For(b).Tick(b);
                if (b.IsAlive) crowd.AddAhead(b);
            };
        yield return () =>
        {
            ranked.RemoveAll(e => !e.IsAlive);
            crowd.PushApart(ranked);
        };
    }

    /// <summary>Lets a hurt enemy's state answer the blow; anything else takes no notice.</summary>
    public void ReactToBeingHurt(Entity creature)
    {
        if (creature.Brain != null && TypeTables.IsEnemy(creature.Kind)) behaviours.For(creature).StateFor(creature).ReactToBeingHurt(creature);
    }

    /// <summary>A disguised one is no enemy yet, so it is neither ranked nor in anything's way; it only watches for the hero.</summary>
    void WakeAmbushers()
    {
        foreach (var e in state.Entities)
            if (e.IsDisguised) behaviours.For(e).Tick(e);
    }
}
