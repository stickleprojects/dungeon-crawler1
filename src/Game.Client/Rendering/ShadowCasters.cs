using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Game.Core;

namespace Game.Client.Rendering;

/// <summary>One thing that may cast a shadow: its world position (feet), kind, and where its feet land on screen (internal px).</summary>
public readonly record struct CasterCandidate(int Id, EntityKind Kind, float X, float Y, float Z, float ScreenX, float ScreenY);

/// <summary>A chosen caster: ellipsoid centre in WORLD units (x, y, z; the caller converts to scene space) and its radii.</summary>
public readonly record struct Caster(int Id, EntityKind Kind, float X, float Y, float Z, Vector3 Radius);

/// <summary>Which characters and chests cast shadows in the lit shader. Client only; no Core state.</summary>
public static class ShadowCasters
{
    /// <summary>Shader array size (the loop bound there is the same constant).</summary>
    public const int Max = 12;

    // Ellipsoid radii in scene units (x and z horizontal, y up). A bigger radius casts a bigger shadow and starts shadowing nearer to the entity.
    static readonly Vector3 _chestRadius = new(0.45f, 0.32f, 0.45f);
    static readonly Vector3 _characterRadius = new(0.35f, 0.9f, 0.35f);

    /// <summary>Ellipsoid radii per entity kind (scene units, x/z are the horizontal axes, y up). The one place to change a size; a boss gets its own row.</summary>
    public static Vector3 RadiusOf(EntityKind kind) => kind switch
    {
        EntityKind.Chest => _chestRadius,
        _ => _characterRadius,
    };

    /// <summary>
    /// The casters to send to the shader: the hero first (always), then the others that are on screen (centre within
    /// <paramref name="marginPx"/> of the target rectangle, so a shadow can still reach the screen) nearest to the hero first,
    /// at most <paramref name="max"/> in all. Ties keep input order (stable), so the choice is deterministic.
    /// </summary>
    public static List<Caster> Select(IReadOnlyList<CasterCandidate> all, int heroId, float screenW, float screenH, float marginPx, int max = Max)
    {
        var chosen = new List<Caster>();
        CasterCandidate? hero = all.Where(candidate => candidate.Id == heroId).Cast<CasterCandidate?>().FirstOrDefault();
        if (hero.HasValue) chosen.Add(ToCaster(hero.Value));
        // OrderBy is stable, so equal distances keep input order.
        var nearestFirst = all
            .Where(candidate => candidate.Id != heroId && !IsOffScreen(candidate, screenW, screenH, marginPx))
            .OrderBy(candidate => DistanceSquared(candidate, hero))
            .Take(Math.Max(0, max - chosen.Count));
        foreach (var candidate in nearestFirst) chosen.Add(ToCaster(candidate));
        return chosen;
    }

    static float DistanceSquared(CasterCandidate candidate, CasterCandidate? hero)
    {
        float dx = candidate.X - (hero?.X ?? candidate.X);
        float dz = candidate.Z - (hero?.Z ?? candidate.Z);
        return dx * dx + dz * dz;
    }

    static bool IsOffScreen(CasterCandidate candidate, float screenW, float screenH, float marginPx) =>
        candidate.ScreenX < -marginPx || candidate.ScreenX > screenW + marginPx
        || candidate.ScreenY < -marginPx || candidate.ScreenY > screenH + marginPx;

    static Caster ToCaster(CasterCandidate candidate)
    {
        var radius = RadiusOf(candidate.Kind);
        return new Caster(candidate.Id, candidate.Kind, candidate.X, candidate.Y + radius.Y, candidate.Z, radius); // centre = feet + radius y
    }
}
