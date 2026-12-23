using System;

namespace Game.Client;

/// <summary>Pure camera maths (no MonoGame), so it can be unit-tested.</summary>
public static class CameraFollow
{
    /// <summary>Within this distance (world units) the eased camera lands on its target; a bigger value makes the camera jump the last stretch to the target, a smaller one lets it creep through sub-pixel steps.</summary>
    public const float DefaultSnapUnits = 0.02f;

    /// <summary>Exponential ease of <paramref name="cam"/> towards <paramref name="target"/> with time constant <paramref name="tau"/> seconds; tau &lt;= 0 locks exactly. Within <paramref name="snap"/> of the target it lands on it (no creep through sub-pixel steps).</summary>
    public static float Ease(float cam, float target, float dt, float tau, float snap = DefaultSnapUnits)
    {
        if (tau <= 0f) return target;
        float blend = 1f - MathF.Exp(-Math.Max(0f, dt) / tau);
        float eased = cam + (target - cam) * blend;
        return MathF.Abs(target - eased) < snap ? target : eased;
    }

    /// <summary>Weight (0..1) of the lean towards an enemy: moves linearly to 1 while an enemy lives, to 0 when not, taking <paramref name="seconds"/> for the full range (0 = jump).</summary>
    public static float LeanWeight(float weight, bool enemyAlive, float dt, float seconds)
    {
        float goal = enemyAlive ? 1f : 0f;
        if (seconds <= 0f) return goal;
        float step = Math.Max(0f, dt) / seconds;
        return weight < goal ? MathF.Min(goal, weight + step) : MathF.Max(goal, weight - step);
    }
}
