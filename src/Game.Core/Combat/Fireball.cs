namespace Game.Core.Combat;

/// <summary>A fireball in flight. Its outcome is decided at launch; the client only draws it.</summary>
public sealed class Fireball
{
    public Vec3 Start { get; init; }
    public Vec3 Target { get; init; }
    public float Apex { get; init; }
    public FireballResult Result { get; init; }
    public int Age { get; internal set; }
    public int Duration { get; init; }

    /// <summary>Where the ball is now (it stops at its impact point).</summary>
    public Vec3 Position
    {
        get
        {
            float s = Duration <= 0 ? Result.S : Result.S * System.Math.Min(1f, (float)Age / Duration);
            return new Vec3(Start.X + (Target.X - Start.X) * s,
                FireballTrace.HeightAt(Start, Target, Apex, s),
                Start.Z + (Target.Z - Start.Z) * s);
        }
    }
}
