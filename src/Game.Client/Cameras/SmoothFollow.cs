using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Entities;

namespace Game.Client.Cameras;

/// <summary>
/// Locked on the interpolated hero position (no smoothing: the entities already move smoothly, and an eased camera only
/// lags behind him and creeps after he stops). Leaning towards a banshee uses a weight that eases only when she appears or dies.
/// </summary>
/// <param name="enemyBias">Share of the hero-to-enemy distance to lean by (0 = locked on the hero).</param>
/// <param name="easeSeconds">Trial aid: ease time constant; 0 or less = no ease.</param>
/// <param name="focusOverride">Trial aid: look at this map point instead of following.</param>
public sealed class SmoothFollow(float enemyBias = 0f, float easeSeconds = 0f, (float X, float Z)? focusOverride = null) : ICameraFollow
{
    public const float LeanSeconds = 0.4f; // seconds for the enemy lean to fade in or out

    float _leanWeight;            // 0..1: how much of the enemy lean is applied (eased on a banshee appearing or dying only)
    float _easedX, _easedZ;       // the eased focus (only with a trial-aid ease time constant)
    bool _focusInitialised;

    public (float X, float Z) Focus(Entity hero, IEnumerable<Entity> entities, Func<Entity, Vec3> renderPos, float frameSeconds)
    {
        var heroPos = renderPos(hero);
        return Focus(heroPos, CameraFollow.LeanInputsOf(entities, heroPos, renderPos), frameSeconds);
    }

    internal (float X, float Z) Focus(Vec3 heroPos, LeanInputs lean, float frameSeconds)
    {
        float focusX = heroPos.X;
        float focusZ = heroPos.Z;
        float leanSeconds = _focusInitialised && easeSeconds <= 0 ? LeanSeconds : 0f;
        _leanWeight = CameraFollow.LeanWeight(_leanWeight, lean.EnemyAlive, frameSeconds, leanSeconds);
        if (lean.HasEnemy && _leanWeight > 0f)
        {
            focusX += (lean.EnemyX - heroPos.X) * enemyBias * _leanWeight;
            focusZ += (lean.EnemyZ - heroPos.Z) * enemyBias * _leanWeight;
        }
        if (focusOverride.HasValue)
        {
            focusX = focusOverride.Value.X;
            focusZ = focusOverride.Value.Z;
        }
        if (easeSeconds > 0) // trial aid (--cam-tau): the old eased camera, to compare
        {
            _easedX = _focusInitialised ? CameraFollow.Ease(_easedX, focusX, frameSeconds, easeSeconds) : focusX;
            _easedZ = _focusInitialised ? CameraFollow.Ease(_easedZ, focusZ, frameSeconds, easeSeconds) : focusZ;
            focusX = _easedX;
            focusZ = _easedZ;
        }
        _focusInitialised = true;
        return (focusX, focusZ);
    }
}
