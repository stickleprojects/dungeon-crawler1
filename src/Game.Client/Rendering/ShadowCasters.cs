using System;
using System.Collections.Generic;
using System.Numerics;
using Game.Core.Entities;

namespace Game.Client.Rendering;

/// <summary>One thing that may cast a shadow: its world position (feet), kind, and where its feet land on screen (internal px).</summary>
public readonly record struct CasterCandidate(int Id, EntityKind Kind, float X, float Y, float Z, float ScreenX, float ScreenY);

/// <summary>A chosen caster: ellipsoid centre in WORLD units (x, y, z; the caller converts to scene space) and its radii.</summary>
public readonly record struct Caster(int Id, EntityKind Kind, float X, float Y, float Z, Vector3 Radius);

/// <summary>
/// Which characters and chests cast shadows in the lit shader. Client only; no Core state. Each frame: <see cref="Clear"/>, <see cref="Add"/>
/// the candidates, <see cref="Select"/>. Its lists are reused, so a frame allocates nothing once they have grown.
/// </summary>
public sealed class ShadowCasters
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

    readonly List<CasterCandidate> _candidates = new();
    readonly List<Caster> _chosen = new(Max + 1);
    /// <summary>Squared distance to the hero of each chosen non-hero caster, in the same order.</summary>
    readonly List<float> _distances = new(Max + 1);

    public void Clear() => _candidates.Clear();

    public void Add(CasterCandidate candidate) => _candidates.Add(candidate);

    /// <summary>
    /// The casters to send to the shader: the hero first (always), then the others that are on screen (centre within
    /// <paramref name="marginPx"/> of the target rectangle, so a shadow can still reach the screen) nearest to the hero first,
    /// at most <paramref name="max"/> in all. Ties keep input order (stable), so the choice is deterministic.
    /// The returned list is overwritten by the next call.
    /// </summary>
    public IReadOnlyList<Caster> Select(int heroId, float screenW, float screenH, float marginPx, int max = Max)
    {
        _chosen.Clear();
        _distances.Clear();
        CasterCandidate? hero = Find(heroId);
        if (hero.HasValue) _chosen.Add(ToCaster(hero.Value));
        int firstOther = _chosen.Count;
        int room = Math.Max(0, max - firstOther);
        foreach (var candidate in _candidates)
        {
            if (candidate.Id == heroId || IsOffScreen(candidate, screenW, screenH, marginPx)) continue;
            InsertByDistance(candidate, DistanceSquared(candidate, hero), firstOther, room);
        }
        return _chosen;
    }

    CasterCandidate? Find(int id)
    {
        foreach (var candidate in _candidates)
        {
            if (candidate.Id == id) return candidate;
        }
        return null;
    }

    /// <summary>Insertion sort that keeps the nearest <paramref name="room"/>: a candidate goes after those at the same distance, so ties keep input order.</summary>
    void InsertByDistance(CasterCandidate candidate, float distanceSquared, int firstOther, int room)
    {
        int at = _distances.Count;
        while (at > 0 && distanceSquared < _distances[at - 1]) at--;
        if (at >= room) return;
        _distances.Insert(at, distanceSquared);
        _chosen.Insert(firstOther + at, ToCaster(candidate));
        if (_distances.Count <= room) return;
        _distances.RemoveAt(room);
        _chosen.RemoveAt(firstOther + room);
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
