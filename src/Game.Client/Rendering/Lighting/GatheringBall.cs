using System;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;

namespace Game.Client.Rendering.Lighting;

/// <summary>
/// The glow growing while an enemy gathers fire: the ball in a thrower's hands, or the whole of one about to burst. It is the player's
/// warning. Read from the world's state, so it needs no events.
/// </summary>
public static class GatheringBall
{
    /// <summary>How far in front of its middle the ball is drawn (units): in its hands, not inside its body.</summary>
    public const float ReachUnits = 0.35f;
    /// <summary>The ball's size at the first tick of the gather, as a share of a ball in flight. Smaller and the warning starts unseen.</summary>
    public const float FirstSize = 0.35f;
    /// <summary>How big the glow round a burster has grown when it goes off, as a share of a ball in flight.</summary>
    public const float BurstSize = 1.6f;

    /// <summary>As the other <c>TryPlace</c>, for an entity of a running session, where it is drawn this frame.</summary>
    public static bool TryPlace(Entity e, WorldSession session, float alpha, out Vec3 at, out float size) =>
        TryPlace(e, session.World.Balance, session.RenderPos(e, alpha), alpha, out at, out size);

    /// <summary>False unless this entity is gathering a ball or about to burst.</summary>
    /// <param name="drawnAt">Where the entity is drawn this frame.</param>
    /// <param name="alpha">How far the frame is from the last tick towards the next, 0 to 1.</param>
    /// <param name="size">As a share of a ball in flight, growing to 1, or to <see cref="BurstSize"/> for a burster.</param>
    public static bool TryPlace(Entity e, Balance balance, Vec3 drawnAt, float alpha, out Vec3 at, out float size)
    {
        at = default;
        size = 0f;
        if (e.Brain?.State != BrainState.WindUp) return false;
        var type = balance.EnemyOf(e.Kind);
        bool bursts = type.Behaviour == EnemyBehaviour.Burst;
        var ball = type.Ball;
        if (ball == null && !bursts) return false;
        float gathered = type.AttackCooldown - e.Cooldown + alpha;
        float full = bursts ? BurstSize : 1f;
        size = FirstSize + (full - FirstSize) * Math.Clamp(gathered / type.WindUpTicks, 0f, 1f);
        at = ball == null
            ? new Vec3(drawnAt.X, drawnAt.Y + type.AimHeight, drawnAt.Z)
            : new Vec3(drawnAt.X + MathF.Sin(e.Facing) * ReachUnits, ball.LaunchHeight, drawnAt.Z + MathF.Cos(e.Facing) * ReachUnits);
        return true;
    }
}
