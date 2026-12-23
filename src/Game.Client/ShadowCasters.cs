using System;
using System.Collections.Generic;
using System.Numerics;
using Game.Core;

namespace Game.Client;

/// <summary>One thing that may cast a shadow: its world position (feet), kind, and where its feet land on screen (internal px).</summary>
public readonly record struct CasterCandidate(int Id, EntityKind Kind, float X, float Y, float Z, float ScreenX, float ScreenY);

/// <summary>A chosen caster: ellipsoid centre in WORLD units (x, y, z; the caller converts to scene space) and its radii.</summary>
public readonly record struct Caster(int Id, EntityKind Kind, float X, float Y, float Z, Vector3 Radius);

/// <summary>Which characters and chests cast shadows in the lit shader. Client only; no Core state.</summary>
public static class ShadowCasters
{
    /// <summary>Shader array size (the loop bound there is the same constant).</summary>
    public const int Max = 12;

    /// <summary>Ellipsoid radii per entity kind (scene units, x/z are the horizontal axes, y up). The one place to change a size; a boss gets its own row.</summary>
    public static Vector3 RadiusOf(EntityKind kind) => kind switch
    {
        EntityKind.Chest => new Vector3(0.45f, 0.32f, 0.45f),
        _ => new Vector3(0.35f, 0.9f, 0.35f),
    };

    /// <summary>
    /// The casters to send to the shader: the hero first (always), then the others that are on screen (centre within
    /// <paramref name="marginPx"/> of the target rectangle, so a shadow can still reach the screen) nearest to the hero first,
    /// at most <paramref name="max"/> in all. Ties keep input order (stable), so the choice is deterministic.
    /// </summary>
    public static List<Caster> Select(IReadOnlyList<CasterCandidate> all, int heroId, float screenW, float screenH, float marginPx, int max = Max)
    {
        var res = new List<Caster>();
        CasterCandidate? hero = null;
        foreach (var c in all) if (c.Id == heroId) { hero = c; break; }
        if (hero.HasValue) res.Add(ToCaster(hero.Value));
        var others = new List<(float d, int i)>();
        for (int i = 0; i < all.Count; i++)
        {
            var c = all[i];
            if (c.Id == heroId) continue;
            if (c.ScreenX < -marginPx || c.ScreenX > screenW + marginPx || c.ScreenY < -marginPx || c.ScreenY > screenH + marginPx) continue;
            float dx = c.X - (hero?.X ?? c.X), dz = c.Z - (hero?.Z ?? c.Z);
            others.Add((dx * dx + dz * dz, i));
        }
        others.Sort((a, b) => a.d != b.d ? a.d.CompareTo(b.d) : a.i.CompareTo(b.i));
        foreach (var (_, i) in others)
        {
            if (res.Count >= max) break;
            res.Add(ToCaster(all[i]));
        }
        return res;
    }

    static Caster ToCaster(CasterCandidate c)
    {
        var r = RadiusOf(c.Kind);
        return new Caster(c.Id, c.Kind, c.X, c.Y + r.Y, c.Z, r); // centre = feet + radius y
    }
}
