using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary><see cref="EnemyBehaviour.Burst"/>: drifts up to the hero, swells and bursts.</summary>
internal sealed class BurstBehaviour(WorldState state, Awareness awareness, Crowd crowd, Blows blows, Damage damage) : IEnemyBehaviour
{
    /// <summary>Its fuse, once lit, runs out whatever the hero does; it stands still meanwhile, so he can leave it behind.</summary>
    public void Tick(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var hero = state.Hero;
        var brain = WorldState.BrainOf(e);

        switch (brain.State)
        {
            case BrainState.Idle:
                if (state.HeroInPlay && awareness.Notices(e, type)) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                if (!state.HeroInPlay) brain.Become(BrainState.Idle);
                else if (state.Map.InReach(e.Pos, hero.Pos, type.AttackRange)) blows.StartWindUp(e, type);
                else crowd.Approach(e, type, hero.Pos, ahead);
                break;
            case BrainState.WindUp:
                if (brain.Cooldown > 0) break;
                if (!state.Immortal) { damage.Die(e, e.Id); break; }
                damage.Explode(e, type); // the stress run keeps its enemies, so this one lives to burst again
                brain.Become(BrainState.Approach);
                break;
            case BrainState.Attack or BrainState.Dead or BrainState.Recover or BrainState.Waking:
                break; // states this behaviour never acts in
            default:
                throw new InvalidOperationException($"enemy {e.Kind} is in unknown state {brain.State}");
        }
    }
}
