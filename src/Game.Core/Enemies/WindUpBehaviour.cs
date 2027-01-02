using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary><see cref="EnemyBehaviour.WindUp"/>: walks up, warns, strikes and recovers.</summary>
internal sealed class WindUpBehaviour(WorldState state, Awareness awareness, Crowd crowd, Blows blows) : IEnemyBehaviour
{
    /// <summary>The attack cooldown runs from the start of the wind-up, so it also times the blow.</summary>
    public void Tick(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var brain = WorldState.BrainOf(e);
        if (!state.HeroInPlay) { brain.Become(BrainState.Idle); return; }

        switch (brain.State)
        {
            case BrainState.Idle:
                if (awareness.Notices(e, type)) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                CloseAndBite(e, type, ahead);
                break;
            case BrainState.WindUp:
                if (brain.Cooldown > type.AttackCooldown - type.WindUpTicks) break;
                blows.Strike(e, type);
                brain.Become(BrainState.Recover);
                break;
            case BrainState.Recover:
                if (brain.Cooldown == 0) brain.Become(BrainState.Approach);
                break;
            case BrainState.Attack or BrainState.Dead or BrainState.Waking:
                break; // states this behaviour never acts in
            default:
                throw new InvalidOperationException($"enemy {e.Kind} is in unknown state {brain.State}");
        }
    }

    /// <summary>Walks up to the hero and, in reach with its cooldown over, winds up.</summary>
    void CloseAndBite(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        if (!state.Map.InReach(e.Pos, state.Hero.Pos, type.AttackRange)) crowd.Approach(e, type, state.Hero.Pos, ahead);
        else if (WorldState.BrainOf(e).Cooldown == 0) blows.StartWindUp(e, type);
    }
}
