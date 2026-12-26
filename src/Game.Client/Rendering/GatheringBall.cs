using System;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;

namespace Game.Client.Rendering;

/// <summary>The ball of fire growing in a thrower's hands while it gathers: the player's warning. Read from the world's state, so it needs no events.</summary>
public static class GatheringBall
{
    /// <summary>How far in front of its middle the ball is drawn (units): in its hands, not inside its body.</summary>
    public const float ReachUnits = 0.35f;
    /// <summary>The ball's size at the first tick of the gather, as a share of a ball in flight. Smaller and the warning starts unseen.</summary>
    public const float FirstSize = 0.35f;

    /// <summary>False unless this entity is gathering a ball.</summary>
    /// <param name="drawnAt">Where the entity is drawn this frame.</param>
    /// <param name="alpha">How far the frame is from the last tick towards the next, 0 to 1.</param>
    /// <param name="size">As a share of a ball in flight, growing to 1.</param>
    public static bool TryPlace(Entity e, Balance balance, Vec3 drawnAt, float alpha, out Vec3 at, out float size)
    {
        at = default;
        size = 0f;
        if (e.Brain?.State != BrainState.WindUp) return false;
        var type = balance.EnemyOf(e.Kind);
        var ball = type.Ball;
        if (ball == null) return false;
        float gathered = type.AttackCooldown - e.Cooldown + alpha;
        size = FirstSize + (1f - FirstSize) * Math.Clamp(gathered / type.WindUpTicks, 0f, 1f);
        at = new Vec3(drawnAt.X + MathF.Sin(e.Facing) * ReachUnits, ball.LaunchHeight, drawnAt.Z + MathF.Cos(e.Facing) * ReachUnits);
        return true;
    }
}
