using System;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>
/// Approaches as <see cref="WindUpApproachState"/> does, unless it is running for its refuge: on the way it bites only a target that
/// has cut it off; at the refuge, any target in reach.
/// </summary>
internal sealed class HomeGroundApproachState : WindUpApproachState
{
    readonly WorldState _state;
    readonly Footing _footing;
    readonly Crowd _crowd;
    readonly Blows _blows;

    public HomeGroundApproachState(ITargetLookup targets, WorldState state, Footing footing, Crowd crowd, Blows blows)
        : base(targets, state, crowd, blows)
    {
        _state = state;
        _footing = footing;
        _crowd = crowd;
        _blows = blows;
    }

    /// <summary>It has a refuge, and its target has not cut it off from it.</summary>
    public bool IsFleeing(Entity creature)
    {
        var refuge = WorldState.BrainOf(creature).Refuge;
        return refuge.HasValue && TryGetTarget(creature, out var target) && !CutOff(creature, target, refuge.Value);
    }

    protected override void Advance(Entity creature, Entity target)
    {
        if (!IsFleeing(creature)) { base.Advance(creature, target); return; }

        var brain = WorldState.BrainOf(creature);
        var type = WorldState.StatBlockOf(creature);
        var refuge = brain.Refuge!.Value;
        bool there = creature.Pos.TileX == refuge.TileX && creature.Pos.TileZ == refuge.TileZ;
        if (!there) _crowd.Approach(creature, refuge);
        else if (creature.Pos.GroundDistanceTo(refuge) > GameConfig.RefugeArriveRadius) Settle(creature, refuge);
        else
        {
            WorldState.WalkerOf(creature).Stop();
            creature.Face(target.Pos);
            if (brain.Cooldown == 0 && _state.Map.InReach(creature.Pos, target.Pos, type.AttackRange)) _blows.StartWindUp(creature, target);
        }
    }

    /// <summary>The last step, to the middle of the refuge tile: a path ends once it is in the tile. It stays in the tile, so crosses no wall.</summary>
    void Settle(Entity creature, Vec3 spot)
    {
        WorldState.WalkerOf(creature).Stop();
        creature.Face(spot);
        float distance = creature.Pos.GroundDistanceTo(spot);
        float k = MathF.Min(1f, _footing.StepOf(creature, _footing.SpeedOf(creature)) / distance);
        var to = new Vec3(creature.Pos.X + (spot.X - creature.Pos.X) * k, creature.Pos.Y, creature.Pos.Z + (spot.Z - creature.Pos.Z) * k);
        if (!_crowd.BlockedBySolid(creature, creature.Pos, to)) creature.PlaceAt(to);
    }

    /// <summary>The target is in its way: in reach, and nearer to the refuge than it is.</summary>
    bool CutOff(Entity creature, Entity target, Vec3 refuge) =>
        _state.Map.InReach(creature.Pos, target.Pos, WorldState.StatBlockOf(creature).AttackRange)
        && target.Pos.GroundDistanceTo(refuge) < creature.Pos.GroundDistanceTo(refuge);
}
