using Game.Core.Maps;
using System;
using Microsoft.Xna.Framework;

namespace Game.Client.Rendering.Lighting;

/// <summary>
/// One frame's point lights, in the fixed-length arrays the light shader takes. Reused from frame to frame, so filling it allocates
/// nothing. Lights beyond the shader's array are dropped, so the painter chooses which torches to add (<see cref="TorchLightSelector"/>)
/// and keeps the slots that fire lights need.
/// </summary>
public sealed class LightBuffer
{
    /// <summary>The length of the shader's LightPos and LightCol arrays (LIGHTS in Lit.fx).</summary>
    public const int Capacity = MapLimits.LightSlots;

    readonly Vector3[] _positions = new Vector3[Capacity];
    readonly Vector3[] _colours = new Vector3[Capacity];

    /// <summary>Scene positions, <see cref="Capacity"/> long; the slots from <see cref="Count"/> on are zero.</summary>
    public Vector3[] Positions => _positions;

    /// <summary>Linear RGB, slot for slot with <see cref="Positions"/>.</summary>
    public Vector3[] Colours => _colours;

    public int Count { get; private set; }

    public void Add(Vector3 position, Vector3 colour)
    {
        // Dropped on purpose: several fireballs, gathering balls and impacts at once are ordinary play and can pass the shader's array.
        // The torches take only what these leave (TorchLightSelector.Budget), so what is dropped is the last fire light added.
        if (Count == Capacity) return;
        _positions[Count] = position;
        _colours[Count] = colour;
        Count++;
    }

    public void Clear()
    {
        Array.Clear(_positions);
        Array.Clear(_colours);
        Count = 0;
    }
}
