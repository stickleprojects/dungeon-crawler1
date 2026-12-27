using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>
/// <see cref="EnemyBehaviour.HomeGround"/>: a <see cref="WindUpBehaviour"/> with a home: badly hurt, it makes for its refuge and heals
/// there until whole. On the way it bites only a hero who has cut it off; at the refuge, any hero in reach.
/// </summary>
internal sealed class HomeGroundBehaviour(
    WorldState state, Footing footing, Crowd crowd, Blows blows, WindUpBehaviour fight, Refuges refuges) : IEnemyBehaviour
{
    public void Tick(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var hero = state.Hero;
        var home = HomeOf(e, type);
        var brain = WorldState.BrainOf(e);
        SeekOrLeaveRefuge(e, home);
        if (brain.Refuge.HasValue) HealAtHome(e, home);
        bool fleeing = brain.Refuge.HasValue && state.HeroInPlay && !CutOff(e, type, brain.Refuge.Value);
        // It does not stand out a bite's cooldown where it is, as one with no home does.
        if (fleeing && brain.State == BrainState.Recover) brain.Become(BrainState.Approach);
        if (!fleeing || brain.State != BrainState.Approach)
        {
            fight.Tick(e, type, ahead);
            return;
        }
        var refuge = brain.Refuge!.Value;
        bool there = e.Pos.TileX == refuge.TileX && e.Pos.TileZ == refuge.TileZ;
        if (!there) crowd.Approach(e, type, refuge, ahead);
        else if (e.Pos.GroundDistanceTo(refuge) > GameConfig.RefugeArriveRadius) Settle(e, type, refuge);
        else
        {
            WorldState.WalkerOf(e).Stop();
            e.Face(hero.Pos);
            if (brain.Cooldown == 0 && state.Map.InReach(e.Pos, hero.Pos, type.AttackRange)) blows.StartWindUp(e, type);
        }
    }

    static HomeGround HomeOf(Entity e, EnemyType type) => type.Home ?? throw new InvalidOperationException($"enemy {e.Kind} has no home ground");

    /// <summary>The last step, to the middle of the refuge tile: a path ends once it is in the tile. It stays in the tile, so crosses no wall.</summary>
    void Settle(Entity e, EnemyType type, Vec3 spot)
    {
        WorldState.WalkerOf(e).Stop();
        e.Face(spot);
        float distance = e.Pos.GroundDistanceTo(spot);
        float k = MathF.Min(1f, footing.StepOf(e, footing.SpeedOf(e, type)) / distance);
        var to = new Vec3(e.Pos.X + (spot.X - e.Pos.X) * k, e.Pos.Y, e.Pos.Z + (spot.Z - e.Pos.Z) * k);
        if (!crowd.BlockedBySolid(e, e.Pos, to)) e.PlaceAt(to);
    }

    /// <summary>An awake one below its retreat share of hit points picks a refuge; a whole one leaves it.</summary>
    void SeekOrLeaveRefuge(Entity e, HomeGround home)
    {
        var brain = WorldState.BrainOf(e);
        if (e.Hp >= e.MaxHp) brain.TakeRefuge(null);
        else if (brain.Refuge == null && brain.State != BrainState.Idle && e.Hp * 100 < e.MaxHp * home.RetreatPercent)
            brain.TakeRefuge(refuges.For(e, home));
    }

    void HealAtHome(Entity e, HomeGround home)
    {
        if (state.TickCount % home.HealIntervalTicks == 0 && footing.IsOnHome(e, home)) e.Heal(1);
    }

    /// <summary>The hero is in its way: in reach, and nearer to the refuge than it is.</summary>
    bool CutOff(Entity e, EnemyType type, Vec3 refuge) =>
        state.Map.InReach(e.Pos, state.Hero.Pos, type.AttackRange) && state.Hero.Pos.GroundDistanceTo(refuge) < e.Pos.GroundDistanceTo(refuge);
}
