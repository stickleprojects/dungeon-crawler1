using System;
using Game.Core;
using Game.Core.Maps;

namespace Game.Bots;

/// <summary>A bot's accuracy: each throw is a seeded roll against it, and one that fails goes wide, to one side of the line of the throw.</summary>
public sealed class FireballAim
{
    const int WholePercent = 100;
    /// <summary>How far past the splash a miss lands from where it was meant, in units. Less and a monster walking into it is still hurt.</summary>
    const float MissBeyondSplashUnits = 1f;

    readonly int _accuracyPercent;
    readonly float _missUnits;
    readonly Rng _rng;

    public FireballAim(int accuracyPercent, float splashUnits, Rng rng)
    {
        _accuracyPercent = accuracyPercent is >= 0 and <= WholePercent ? accuracyPercent
            : throw new ArgumentOutOfRangeException(nameof(accuracyPercent), accuracyPercent, "must be from 0 to 100");
        _missUnits = splashUnits >= 0f ? splashUnits + MissBeyondSplashUnits
            : throw new ArgumentOutOfRangeException(nameof(splashUnits), splashUnits, "must not be negative");
        _rng = rng;
    }

    /// <summary>One roll for one throw: null when it goes where it is meant to, else the floor point it goes to instead.</summary>
    public Vec3? RollMissPoint(Vec3 from, Vec3 intended, TileMap map)
    {
        if (_rng.NextInt(0, WholePercent) < _accuracyPercent) return null;
        float length = from.GroundDistanceTo(intended);
        // With the target on his own spot the throw has no line: any direction does.
        float alongX = length > 0f ? (intended.X - from.X) / length : 1f;
        float alongZ = length > 0f ? (intended.Z - from.Z) / length : 0f;
        float side = _rng.NextInt(0, 2) == 0 ? _missUnits : -_missUnits;
        var wide = new Vec3(intended.X - alongZ * side, 0f, intended.Z + alongX * side);
        // Off the map the game refuses the order: the other side then.
        return map.InBounds(wide.TileX, wide.TileZ) ? wide : new Vec3(intended.X + alongZ * side, 0f, intended.Z - alongX * side);
    }
}
