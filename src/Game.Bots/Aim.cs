using System;
using Game.Core;

namespace Game.Bots;

/// <summary>A player's aim: the throw lands somewhere within <c>error</c> units of where he means it to, drawn from a seeded generator.</summary>
public sealed class Aim(float error, Rng rng)
{
    /// <summary>The steps either side of the target that a miss is drawn from.</summary>
    const int Steps = 1000;

    public Vec3 At(Vec3 target)
    {
        if (error <= 0f) return target;
        while (true)
        {
            // Drawn in a square and kept when inside the circle: no trigonometry, so the same on every platform.
            int x = rng.NextInt(-Steps, Steps + 1), z = rng.NextInt(-Steps, Steps + 1);
            if (x * x + z * z <= Steps * Steps) return new Vec3(target.X + error * x / Steps, target.Y, target.Z + error * z / Steps);
        }
    }
}
