using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Entities;

namespace Game.Client.Cameras;

/// <summary>Where the smooth camera leans: whether a banshee exists, whether she lives, and the point to lean towards (the hero when there is none).</summary>
public readonly record struct LeanInputs(bool HasEnemy, bool EnemyAlive, float EnemyX, float EnemyZ);

/// <summary>Pure camera maths (no MonoGame), so it can be unit-tested.</summary>
public static class CameraFollow
{
    /// <summary>Within this distance (world units) the eased camera lands on its target; a bigger value makes the camera jump the last stretch to the target, a smaller one lets it creep through sub-pixel steps.</summary>
    public const float DefaultSnapUnits = 0.02f;

    /// <summary>Exponential ease of <paramref name="camera"/> towards <paramref name="target"/> with time constant <paramref name="tau"/> seconds; tau &lt;= 0 locks exactly. Within <paramref name="snap"/> of the target it lands on it (no creep through sub-pixel steps).</summary>
    public static float Ease(float camera, float target, float dt, float tau, float snap = DefaultSnapUnits)
    {
        if (tau <= 0f) return target;
        float blend = 1f - MathF.Exp(-Math.Max(0f, dt) / tau);
        float eased = camera + (target - camera) * blend;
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

    /// <summary>The old look's focus: the --focus override, else the midpoint between the hero and the first banshee (dead or alive), else the hero.</summary>
    public static (float X, float Z) LegacyFocus(Vec3 hero, IEnumerable<Entity> entities, (float X, float Z)? focusOverride)
    {
        if (focusOverride.HasValue) return focusOverride.Value;
        Vec3 other = hero;
        foreach (var entity in entities)
        {
            if (entity.Kind != EntityKind.Banshee) continue;
            other = entity.Pos;
            break;
        }
        return ((hero.X + other.X) / 2, (hero.Z + other.Z) / 2);
    }

    /// <summary>The first banshee (dead or alive) as the smooth camera's lean target, at the position <paramref name="renderPos"/> gives; with no banshee the target is the hero's position.</summary>
    public static LeanInputs LeanInputsOf(IEnumerable<Entity> entities, Vec3 heroPos, Func<Entity, Vec3> renderPos)
    {
        foreach (var entity in entities)
        {
            if (entity.Kind != EntityKind.Banshee) continue;
            var target = renderPos(entity);
            return new LeanInputs(true, entity.IsAlive, target.X, target.Z);
        }
        return new LeanInputs(false, false, heroPos.X, heroPos.Z);
    }
}
