using System;

namespace Game.Core;

/// <summary>
/// A position in the scene space of the brief: X right, Y up from the ground (height), Z along the ground
/// towards the viewer. Distances are in tiles. A tile (tx, tz) covers x in [tx, tx+1) and z in [tz, tz+1).
/// </summary>
public readonly record struct Vec3(float X, float Y, float Z)
{
    public static Vec3 operator +(Vec3 a, Vec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vec3 operator -(Vec3 a, Vec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vec3 operator *(Vec3 a, float k) => new(a.X * k, a.Y * k, a.Z * k);

    /// <summary>Distance along the ground only (ignores height).</summary>
    public float GroundDistanceTo(Vec3 o)
    {
        float dx = X - o.X, dz = Z - o.Z;
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    public int TileX => (int)MathF.Floor(X);
    public int TileZ => (int)MathF.Floor(Z);
}
