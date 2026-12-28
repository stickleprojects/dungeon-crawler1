using System;
using System.Collections.Generic;
using Game.Client.Cameras;
using Microsoft.Xna.Framework;

namespace Game.Client.Rendering.Lighting;

/// <summary>
/// One frame's shadow casters, in the fixed-length arrays the light shader takes. Every slot is safe to evaluate: the compiled
/// loops read past the casters in use, and with a zero radius there (a divide by zero) the Android emulator drew walls and chest
/// near black (ROADMAP).
/// </summary>
public sealed class CasterSlots
{
    // A slot with no caster holds a sphere that no pixel is inside, no shadow ray reaches and no contact shadow touches.
    // Scene units. The position is below the floor and behind the map's origin (scene z is never negative on a map).
    // The radius is large so that the shader's squared distance in radii stays in the hundreds, well inside mediump.
    const float UnusedCoordinateUnits = -100f;
    const float UnusedRadiusUnits = 10f;

    readonly Vector3[] _positions = new Vector3[ShadowCasters.Max];
    readonly Vector3[] _radii = new Vector3[ShadowCasters.Max];

    public CasterSlots() => Fill(Array.Empty<Caster>());

    /// <summary>Ellipsoid centres in scene units, <see cref="ShadowCasters.Max"/> long.</summary>
    public Vector3[] Positions => _positions;

    /// <summary>Ellipsoid radii in scene units, slot for slot with <see cref="Positions"/>; never zero.</summary>
    public Vector3[] Radii => _radii;

    public int Count { get; private set; }

    /// <summary>Replaces the contents with <paramref name="casters"/> (world positions), in order.</summary>
    public void Fill(IReadOnlyList<Caster> casters)
    {
        if (casters.Count > ShadowCasters.Max)
        {
            throw new ArgumentOutOfRangeException(nameof(casters), casters.Count, $"The shader takes at most {ShadowCasters.Max} casters.");
        }
        Array.Fill(_positions, new Vector3(UnusedCoordinateUnits));
        Array.Fill(_radii, new Vector3(UnusedRadiusUnits));
        for (int i = 0; i < casters.Count; i++)
        {
            var scene = Camera.ToScene(casters[i].X, casters[i].Y, casters[i].Z);
            var radius = casters[i].Radius;
            _positions[i] = new Vector3(scene.X, scene.Y, scene.Z);
            _radii[i] = new Vector3(radius.X, radius.Y, radius.Z);
        }
        Count = casters.Count;
    }
}
