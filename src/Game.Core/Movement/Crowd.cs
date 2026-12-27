using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.State;

namespace Game.Core.Movement;

/// <summary>Enemies among each other: who goes first, and how each one moves without taking another's room.</summary>
internal sealed class Crowd
{
    readonly WorldState _state;
    readonly Footing _footing;
    readonly Walking _walking;

    /// <summary>Some enemy in the world is solid.</summary>
    readonly bool _hasSolid;

    /// <summary>One per enemy type, since each keeps its own room from walls.</summary>
    readonly Dictionary<EntityKind, EnemySpacing> _spacing = new();

    public Crowd(WorldState state, Footing footing, Walking walking)
    {
        _state = state;
        _footing = footing;
        _walking = walking;
        // No entity joins a world later, so this is settled at the start.
        _hasSolid = state.Entities.Any(e => TypeTables.IsEnemy(e.Kind) && state.Balance.EnemyOf(e.Kind).Solid);
    }

    public EnemySpacing SpacingFor(EntityKind kind)
    {
        if (!_spacing.TryGetValue(kind, out var spacing))
            _spacing[kind] = spacing = new EnemySpacing(_footing.GroundOf(kind), _state.Balance.EnemyOf(kind).WallClearance);
        return spacing;
    }

    /// <summary>The living enemies, front first.</summary>
    public List<Entity> RankedEnemies()
    {
        var ranked = new List<(EnemyRank Rank, Entity Enemy)>();
        foreach (var e in _state.Entities)
            if (e.IsEnemy && e.IsAlive) ranked.Add((new EnemyRank(WorldState.BrainOf(e).State, PathLeft(e), e.Id), e));
        ranked.Sort((a, b) => a.Rank.CompareTo(b.Rank));
        return ranked.ConvertAll(r => r.Enemy);
    }

    /// <summary>How far an approaching enemy still has to walk; one with no path yet is last. Attacking and idle ones are not walking.</summary>
    static float PathLeft(Entity e)
    {
        if (WorldState.BrainOf(e).State != BrainState.Approach) return 0f;
        if (!e.IsMoving) return float.MaxValue;
        return WorldState.WalkerOf(e).LengthLeft(e.Pos);
    }

    /// <summary>Pushes out the overlap the steps have left.</summary>
    public void PushApart(List<Entity> ranked)
    {
        var placed = new List<Neighbour>(ranked.Count);
        foreach (var b in ranked)
        {
            var type = _state.Balance.EnemyOf(b.Kind);
            var to = SpacingFor(b.Kind).Push(b.Id, b.Pos, type.Spacing, _footing.StepOf(b, _footing.SpeedOf(b, type)), placed);
            if (!BlockedBySolid(b, b.Pos, to)) MoveEnemy(b, to);
            placed.Add(NeighbourOf(b));
        }
    }

    public Neighbour NeighbourOf(Entity e)
    {
        var type = _state.Balance.EnemyOf(e.Kind);
        return new Neighbour(e.Pos, type.Spacing, type.Solid);
    }

    /// <summary>True if the move would take this enemy, or a solid one, into the room of another (<see cref="EnemySpacing.BreaksSolidRule"/>).</summary>
    public bool BlockedBySolid(Entity mover, Vec3 from, Vec3 to)
    {
        if (!_hasSolid) return false; // the usual case: no search over every pair
        var moving = NeighbourOf(mover) with { Pos = from };
        foreach (var other in _state.Entities)
            if (other != mover && other.IsEnemy && other.IsAlive && EnemySpacing.BreaksSolidRule(moving, to, NeighbourOf(other))) return true;
        return false;
    }

    /// <summary>Moves an enemy off its path (a slide or push); a new tile makes it plan again next tick, so no step crosses a wall.</summary>
    public static void MoveEnemy(Entity e, Vec3 to)
    {
        bool newTile = to.TileX != e.Pos.TileX || to.TileZ != e.Pos.TileZ;
        e.PlaceAt(to);
        if (newTile) WorldState.WalkerOf(e).ReplanNow();
    }

    /// <summary>One approach step along the path, kept clear of the enemies ahead.</summary>
    public void Approach(Entity b, EnemyType type, Vec3 target, IReadOnlyList<Neighbour> ahead)
    {
        if (!_walking.Plan(b, target)) return;
        var walker = WorldState.WalkerOf(b);
        var from = b.Pos;
        float speed = _footing.SpeedOf(b, type);
        float step = _footing.StepOf(b, speed);
        int pathIndex = walker.Index;
        var waypoint = walker.IsMoving ? walker.Next : target;
        var aim = BodyLineClear(_footing.GroundOf(b.Kind), from, target, type.WallClearance) ? target : waypoint;
        _walking.Follow(b, speed);
        var to = b.Pos;
        var kept = SpacingFor(b.Kind).Step(b.Id, from, to, aim, type.Spacing, step, ahead);
        if (BlockedBySolid(b, from, kept)) kept = from;
        if (kept == to) return;
        b.PlaceAt(from);
        walker.RewindTo(pathIndex);
        MoveEnemy(b, kept);
    }

    /// <summary>The straight line is free of walls (to this body) on both sides of it, not only at its centre.</summary>
    static bool BodyLineClear(TileMap ground, Vec3 a, Vec3 b, float clearance)
    {
        float dx = b.X - a.X, dz = b.Z - a.Z;
        float length = MathF.Sqrt(dx * dx + dz * dz);
        if (length <= 0f) return true;
        float sideX = -dz / length * clearance, sideZ = dx / length * clearance;
        return ground.LineClear(a.X + sideX, a.Z + sideZ, b.X + sideX, b.Z + sideZ) && ground.LineClear(a.X - sideX, a.Z - sideZ, b.X - sideX, b.Z - sideZ);
    }
}
