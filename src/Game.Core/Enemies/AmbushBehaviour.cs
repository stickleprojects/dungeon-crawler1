using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary><see cref="EnemyBehaviour.Ambush"/>: once awake, hops after the hero and bites. Waking it is <see cref="Awareness"/>'s.</summary>
internal sealed class AmbushBehaviour(WorldState state, Crowd crowd, Blows blows) : IEnemyBehaviour
{
    public static HopGait GaitOf(Entity e, EnemyType type) => type.Hop ?? throw new InvalidOperationException($"enemy {e.Kind} has no hop");

    /// <summary>Awake, it never sleeps again. It gapes only with its feet on the ground, and goes on hopping after him between bites.</summary>
    public void Tick(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var hero = state.Hero;
        var brain = WorldState.BrainOf(e);
        var gait = GaitOf(e, type);
        bool grounded = brain.HopTick == 0 || brain.HopTick >= gait.AirTicks;

        switch (brain.State)
        {
            case BrainState.Waking:
                if (brain.Cooldown == 0) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                if (grounded && (!state.HeroInPlay || state.Map.InReach(e.Pos, hero.Pos, type.AttackRange)))
                {
                    brain.SetHopTick(0);
                    if (!state.HeroInPlay) { WorldState.WalkerOf(e).Stop(); break; }
                    e.Face(hero.Pos);
                    if (brain.Cooldown == 0) blows.StartWindUp(e, type);
                    else WorldState.WalkerOf(e).Stop();
                }
                else Hop(e, type, gait, ahead);
                break;
            case BrainState.WindUp:
                if (brain.Cooldown > type.AttackCooldown - type.WindUpTicks) { e.Face(hero.Pos); break; }
                blows.Strike(e, type);
                brain.Become(BrainState.Approach);
                break;
            case BrainState.Idle or BrainState.Attack or BrainState.Dead or BrainState.Recover:
                break; // states this behaviour never acts in
            default:
                throw new InvalidOperationException($"enemy {e.Kind} is in unknown state {brain.State}");
        }
    }

    /// <summary>One tick of a hop: forward and along its arc while in the air (only along the arc once in reach), then still.</summary>
    void Hop(Entity e, EnemyType type, HopGait gait, IReadOnlyList<Neighbour> ahead)
    {
        var hero = state.Hero;
        var brain = WorldState.BrainOf(e);
        int tick = brain.HopTick;
        float height = 0f;
        if (tick < gait.AirTicks)
        {
            if (state.HeroInPlay && !state.Map.InReach(e.Pos, hero.Pos, type.AttackRange)) crowd.Approach(e, type, hero.Pos, ahead);
            height = gait.Height * MathF.Max(0f, DeterministicMath.Sin(MathF.PI * (tick + 1) / gait.AirTicks));
        }
        e.SetHeight(height);
        brain.SetHopTick((tick + 1) % (gait.AirTicks + gait.RestTicks));
    }
}
