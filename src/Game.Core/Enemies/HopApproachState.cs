using System;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Hops after its target; it winds up to bite only with its feet on the ground, and goes on hopping between bites.</summary>
internal sealed class HopApproachState(ITargetLookup targets, WorldState state, Crowd crowd, Blows blows) : ApproachState(targets)
{
    /// <summary>How it hops; throws, naming the kind, for a creature that does not.</summary>
    public static HopGait GaitOf(Entity creature) =>
        WorldState.StatBlockOf(creature).Hop ?? throw new InvalidOperationException($"enemy {creature.Kind} has no hop");

    protected override void Advance(Entity creature, Entity target)
    {
        var brain = WorldState.BrainOf(creature);
        var gait = GaitOf(creature);
        bool grounded = brain.HopTick == 0 || brain.HopTick >= gait.AirTicks;
        if (grounded && state.Map.InReach(creature.Pos, target.Pos, WorldState.StatBlockOf(creature).AttackRange))
        {
            brain.SetHopTick(0);
            creature.Face(target.Pos);
            if (brain.Cooldown == 0) blows.StartWindUp(creature, target);
            else WorldState.WalkerOf(creature).Stop();
        }
        else Hop(creature, target, gait);
    }

    /// <summary>One tick of a hop: forward and along its arc while in the air (only along the arc once in reach), then still.</summary>
    void Hop(Entity creature, Entity target, HopGait gait)
    {
        var brain = WorldState.BrainOf(creature);
        int tick = brain.HopTick;
        float height = 0f;
        if (tick < gait.AirTicks)
        {
            if (!state.Map.InReach(creature.Pos, target.Pos, WorldState.StatBlockOf(creature).AttackRange)) crowd.Approach(creature, target.Pos);
            height = gait.Height * MathF.Max(0f, DeterministicMath.Sin(MathF.PI * (tick + 1) / gait.AirTicks));
        }
        creature.SetHeight(height);
        brain.SetHopTick((tick + 1) % (gait.AirTicks + gait.RestTicks));
    }
}
