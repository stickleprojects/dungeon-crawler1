using System;
using Game.Core.Maps;

namespace Game.Core.Combat;

public enum FireballOutcome { Landed, HitWall }

/// <param name="Impact">Where it lands, or where it strikes the wall.</param>
/// <param name="S">How far along the flight (0..1) the impact is.</param>
public readonly record struct FireballResult(FireballOutcome Outcome, Vec3 Impact, int WallTileX, int WallTileZ, float S, float GroundLength);

/// <summary>
/// The lob: the ground path is a straight line, and the height is the straight line between launch height
/// and target height plus a parabola of height <c>apex</c> in the middle. The ball hits a wall tile if, where
/// it crosses that tile, its height is below the wall's height; otherwise it lands on its target.
/// </summary>
public static class FireballTrace
{
    public static float HeightAt(Vec3 from, Vec3 to, float apex, float s) =>
        from.Y + (to.Y - from.Y) * s + 4f * apex * s * (1f - s);

    public static FireballResult Trace(TileMap map, Vec3 from, Vec3 to, float apex)
    {
        float dx = to.X - from.X, dz = to.Z - from.Z;
        float length = MathF.Sqrt(dx * dx + dz * dz);
        var landed = new FireballResult(FireballOutcome.Landed, to, -1, -1, 1f, length);
        if (length < 1e-6f) return landed;

        // Walk the tiles the ground line crosses, in order, with the flight fraction s at which it enters and leaves each.
        int tx = (int)MathF.Floor(from.X), tz = (int)MathF.Floor(from.Z);
        int stepX = dx > 0 ? 1 : -1, stepZ = dz > 0 ? 1 : -1;
        float tMaxX = dx != 0 ? ((dx > 0 ? tx + 1 : tx) - from.X) / dx : float.PositiveInfinity;
        float tMaxZ = dz != 0 ? ((dz > 0 ? tz + 1 : tz) - from.Z) / dz : float.PositiveInfinity;
        float tDeltaX = dx != 0 ? MathF.Abs(1f / dx) : float.PositiveInfinity;
        float tDeltaZ = dz != 0 ? MathF.Abs(1f / dz) : float.PositiveInfinity;

        float sIn = 0f;
        int guard = (int)(MathF.Abs(dx) + MathF.Abs(dz)) + 4;
        for (int i = 0; i < guard; i++)
        {
            float sOut = MathF.Min(1f, MathF.Min(tMaxX, tMaxZ));
            float wall = map.HeightAt(tx, tz);
            if (wall > 0f)
            {
                float s = HitWithin(from, to, apex, wall, sIn, sOut);
                if (s >= 0f)
                {
                    var p = new Vec3(from.X + dx * s, HeightAt(from, to, apex, s), from.Z + dz * s);
                    return new FireballResult(FireballOutcome.HitWall, p, tx, tz, s, length);
                }
            }
            if (sOut >= 1f) break;
            sIn = sOut;
            if (tMaxX < tMaxZ) { tx += stepX; tMaxX += tDeltaX; }
            else if (tMaxZ < tMaxX) { tz += stepZ; tMaxZ += tDeltaZ; }
            else { tx += stepX; tz += stepZ; tMaxX += tDeltaX; tMaxZ += tDeltaZ; }
        }
        return landed;
    }

    /// <summary>The first s in [sIn, sOut] at which the ball is below the wall, or -1. The height is concave in s, so the lowest points are the ends.</summary>
    static float HitWithin(Vec3 from, Vec3 to, float apex, float wall, float sIn, float sOut)
    {
        if (HeightAt(from, to, apex, sIn) < wall) return sIn;
        if (HeightAt(from, to, apex, sOut) >= wall) return -1f;
        float lo = sIn, hi = sOut; // above at lo, below at hi: find the crossing
        for (int i = 0; i < 30; i++)
        {
            float mid = 0.5f * (lo + hi);
            if (HeightAt(from, to, apex, mid) < wall) hi = mid; else lo = mid;
        }
        return hi;
    }
}
