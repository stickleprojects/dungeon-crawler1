using System;
using System.Collections.Generic;
using Game.Core.Entities;
using Game.Core.Maps;

namespace Game.Core.Movement;

/// <summary>An enemy that another one must keep its distance from: where it is and how far apart its type keeps.</summary>
public readonly record struct Neighbour(Vec3 Pos, float Spacing, bool Solid = false);

/// <summary>Who goes first. The lowest rank is the front one: it is never blocked or pushed by the others.</summary>
public readonly record struct EnemyRank(BrainState State, float PathLeft, EntityId Id) : IComparable<EnemyRank>
{
    public int CompareTo(EnemyRank other)
    {
        int byState = Order(State).CompareTo(Order(other.State));
        if (byState != 0) return byState;
        int byPath = PathLeft.CompareTo(other.PathLeft);
        return byPath != 0 ? byPath : Id.CompareTo(other.Id);
    }

    static int Order(BrainState state) => state switch
    {
        BrainState.Attack or BrainState.WindUp or BrainState.Recover or BrainState.Waking => 0,
        BrainState.Approach => 1,
        BrainState.Idle => 2,
        BrainState.Dead => throw new ArgumentOutOfRangeException(nameof(state), state, "only living enemies are ranked"),
    };
}

/// <summary>
/// Keeps enemies from overlapping: a step towards a higher-ranked enemy that would come too close is turned into a slide round
/// it (or a wait), and overlap that is left over is undone by moving the lower-ranked one. It holds no state and uses no randomness.
/// The minimum between two enemies is the larger of their spacings.
/// <paramref name="wallClearance"/> is the room the moved enemy keeps from walls (its type's).
/// </summary>
public sealed class EnemySpacing(TileMap map, float wallClearance)
{
    /// <summary>Below this a distance counts as zero, and a change of distance as none (units; float noise).</summary>
    const float Epsilon = 1e-5f;
    /// <summary>How much further from the aim a slide may end: a step round a blocker that is dead in line starts sideways (units; a normal step is 0.073).</summary>
    const float InLineSlack = 0.005f;
    /// <summary>Turns ids into well separated directions, for two enemies on the same point (radians).</summary>
    const float GoldenAngle = 2.39996323f;

    /// <summary>
    /// The solid rule: true if the move brings <paramref name="mover"/> within the two spacings' larger one of an enemy when either of
    /// them is solid. Moving apart is always allowed, so two that start too close can still separate.
    /// </summary>
    public static bool BreaksSolidRule(Neighbour mover, Vec3 to, Neighbour other)
    {
        if (!mover.Solid && !other.Solid) return false;
        float d = to.GroundDistanceTo(other.Pos);
        return d < MathF.Max(mover.Spacing, other.Spacing) - Epsilon && d < mover.Pos.GroundDistanceTo(other.Pos) - Epsilon;
    }

    /// <summary>
    /// Where an approaching enemy ends up when it wants to step from <paramref name="from"/> to <paramref name="to"/>:
    /// <paramref name="to"/> if that brings it too close to nobody; else a step of <paramref name="step"/> units round the one in
    /// the way, on the side towards <paramref name="aim"/>; else <paramref name="from"/> (wait).
    /// </summary>
    public Vec3 Step(EntityId id, Vec3 from, Vec3 to, Vec3 aim, float spacing, float step, IReadOnlyList<Neighbour> ahead)
    {
        if (!TryFindBlocker(from, to, spacing, ahead, out var blocker)) return to;
        var slid = Clear(from, SlideRound(id, from, blocker.Pos, aim, step));
        if (TryFindBlocker(from, slid, spacing, ahead, out _)) return from;
        // Only towards the aim (in line with it, a hair away is expected): a slide that leads back would be undone next tick, so the enemy would shake.
        return slid.GroundDistanceTo(aim) <= from.GroundDistanceTo(aim) + InLineSlack ? slid : from;
    }

    /// <summary>Where an enemy ends up after it is moved out of the higher-ranked ones it overlaps, at most <paramref name="step"/> units.</summary>
    public Vec3 Push(EntityId id, Vec3 pos, float spacing, float step, IReadOnlyList<Neighbour> ahead)
    {
        float pushX = 0f, pushZ = 0f;
        foreach (var other in ahead)
        {
            float min = MathF.Max(spacing, other.Spacing);
            float d = pos.GroundDistanceTo(other.Pos);
            if (d >= min) continue;
            var (awayX, awayZ) = d > Epsilon ? ((pos.X - other.Pos.X) / d, (pos.Z - other.Pos.Z) / d) : DirectionOf(id);
            pushX += awayX * (min - d);
            pushZ += awayZ * (min - d);
        }
        float length = MathF.Sqrt(pushX * pushX + pushZ * pushZ);
        if (length <= Epsilon) return pos;
        float k = MathF.Min(1f, step / length);
        return Clear(pos, new Vec3(pos.X + pushX * k, pos.Y, pos.Z + pushZ * k));
    }

    /// <summary>The nearest one that the move from <paramref name="from"/> to <paramref name="to"/> comes too close to. Moving away from it is never blocked.</summary>
    static bool TryFindBlocker(Vec3 from, Vec3 to, float spacing, IReadOnlyList<Neighbour> ahead, out Neighbour blocker)
    {
        blocker = default;
        float nearest = float.MaxValue;
        foreach (var other in ahead)
        {
            float d = to.GroundDistanceTo(other.Pos);
            bool tooClose = d < MathF.Max(spacing, other.Spacing) - Epsilon && d < from.GroundDistanceTo(other.Pos) - Epsilon;
            if (!tooClose || d >= nearest) continue;
            nearest = d;
            blocker = other;
        }
        return nearest < float.MaxValue;
    }

    /// <summary>A step along the circle round the blocker, on the side that leads towards the aim; exactly in line, even ids go one way and odd ids the other.</summary>
    static Vec3 SlideRound(EntityId id, Vec3 from, Vec3 blocker, Vec3 aim, float step)
    {
        float rx = from.X - blocker.X, rz = from.Z - blocker.Z;
        float d = MathF.Sqrt(rx * rx + rz * rz);
        var (nx, nz) = d > Epsilon ? (rx / d, rz / d) : DirectionOf(id);
        float tx = -nz, tz = nx;
        float towards = tx * (aim.X - from.X) + tz * (aim.Z - from.Z);
        bool otherSide = MathF.Abs(towards) <= Epsilon ? id.Value % 2 != 0 : towards < 0f;
        if (otherSide) { tx = -tx; tz = -tz; }
        return new Vec3(from.X + tx * step, from.Y, from.Z + tz * step);
    }

    /// <summary><paramref name="to"/> if it has room beside the walls; else the move along x only, else along z only, else no move.</summary>
    public Vec3 Clear(Vec3 from, Vec3 to)
    {
        if (HasRoom(to)) return to;
        var alongX = new Vec3(to.X, to.Y, from.Z);
        if (HasRoom(alongX)) return alongX;
        var alongZ = new Vec3(from.X, to.Y, to.Z);
        return HasRoom(alongZ) ? alongZ : from;
    }

    /// <summary>On floor, with no wall within the clearance (a circle, so a corner can be rounded).</summary>
    bool HasRoom(Vec3 p)
    {
        float c = wallClearance;
        for (int x = (int)MathF.Floor(p.X - c); x <= (int)MathF.Floor(p.X + c); x++)
            for (int z = (int)MathF.Floor(p.Z - c); z <= (int)MathF.Floor(p.Z + c); z++)
            {
                if (map.IsFloor(x, z)) continue;
                float dx = p.X - Math.Clamp(p.X, x, x + 1), dz = p.Z - Math.Clamp(p.Z, z, z + 1);
                if (dx * dx + dz * dz < c * c) return false;
            }
        return true;
    }

    static (float X, float Z) DirectionOf(EntityId id) => (DeterministicMath.Cos(id.Value * GoldenAngle), DeterministicMath.Sin(id.Value * GoldenAngle));
}
