using System;
using System.Collections.Generic;
using Game.Client.Maps;

namespace Game.Client.Rendering.Lighting;

/// <summary>
/// Chooses which of a map's torches light the frame, when the light shader has fewer slots than the map has torches: those nearest the
/// middle of the view. A torch that loses its slot fades out before the next one fades in, so a choice that changes does not pop.
/// It keeps its state between frames and allocates nothing after it is made. The flames are drawn for every torch, chosen or not.
/// </summary>
public sealed class TorchLightSelector
{
    /// <summary>Ticks a torch light takes to fade fully in or out (a fifth of a second). Longer looks laggy as the view moves; 0 pops.</summary>
    public const float FadeTicks = 6f;

    /// <summary>A torch already chosen counts as this many units nearer, so two torches at about the same distance do not swap back and forth.</summary>
    public const float KeepMarginUnits = 1.5f;

    /// <summary>
    /// Slots left free for fire when the map has more torches than the shader has slots, so that casting a fireball (and then its impact,
    /// which takes the same slot) does not take a torch out of the picture.
    /// </summary>
    public const int FireReserve = 1;

    /// <summary>The clock going back further than this is a restart or a rewind: the new choice is shown at once.</summary>
    const float RewindTicks = 1f;

    readonly (float X, float Z)[] _positions;
    readonly float[] _strengths;
    readonly float[] _ranks; // distance to the view, less the keep margin when chosen last time
    readonly int[] _byRank;  // torch indices, best first; kept between frames, so the sort has little to do
    readonly bool[] _chosen;
    float _tick;
    bool _started;

    public TorchLightSelector(IReadOnlyList<Torch> torches)
    {
        _positions = new (float, float)[torches.Count];
        _strengths = new float[torches.Count];
        _ranks = new float[torches.Count];
        _byRank = new int[torches.Count];
        _chosen = new bool[torches.Count];
        for (int i = 0; i < torches.Count; i++)
        {
            _positions[i] = torches[i].MountPoint;
            _byRank[i] = i;
        }
    }

    /// <summary>
    /// How many torches may light a frame that already has <paramref name="otherLights"/> other lights (fire and the like), which are never
    /// given up for a torch.
    /// </summary>
    public static int Budget(int torchCount, int otherLights)
    {
        int free = LightBuffer.Capacity - otherLights;
        if (torchCount > LightBuffer.Capacity) free = Math.Min(free, LightBuffer.Capacity - FireReserve);
        return Math.Max(0, free);
    }

    /// <summary>How bright torch <paramref name="torch"/> is this frame, 0 (no light) to 1; the index is that of the list given at the start.</summary>
    public float Strength(int torch) => _strengths[torch];

    /// <summary>Call once a frame, before the strengths are read.</summary>
    /// <param name="viewX">The floor point in the middle of the view.</param>
    /// <param name="viewZ">The same, along z.</param>
    /// <param name="budget">The most torches that may be lit (<see cref="Budget"/>).</param>
    /// <param name="tick">The fractional tick of the frame; the fades follow it, not the frame rate.</param>
    public void Update(float viewX, float viewZ, int budget, float tick)
    {
        if (budget < 0) throw new ArgumentOutOfRangeException(nameof(budget), budget, "a torch budget cannot be negative");
        bool snap = !_started || tick < _tick - RewindTicks;
        float step = snap ? 0f : Math.Max(0f, tick - _tick) / FadeTicks;
        _started = true;
        _tick = tick;
        Choose(viewX, viewZ, budget);
        if (snap)
        {
            for (int i = 0; i < _strengths.Length; i++) _strengths[i] = _chosen[i] ? 1f : 0f;
            return;
        }
        for (int i = 0; i < _strengths.Length; i++)
        {
            if (!_chosen[i]) _strengths[i] = Math.Max(0f, _strengths[i] - step);
        }
        int lit = DropOverBudget(budget);
        FadeInChosen(budget, step, lit);
    }

    void Choose(float viewX, float viewZ, int budget)
    {
        for (int i = 0; i < _positions.Length; i++)
        {
            float dx = _positions[i].X - viewX, dz = _positions[i].Z - viewZ;
            _ranks[i] = MathF.Sqrt(dx * dx + dz * dz) - (_chosen[i] ? KeepMarginUnits : 0f);
        }
        // Insertion sort: stable (equal distances keep their order) and next to free when little has changed since the last frame.
        for (int i = 1; i < _byRank.Length; i++)
        {
            int torch = _byRank[i];
            int at = i;
            for (; at > 0 && _ranks[torch] < _ranks[_byRank[at - 1]]; at--) _byRank[at] = _byRank[at - 1];
            _byRank[at] = torch;
        }
        for (int i = 0; i < _byRank.Length; i++) _chosen[_byRank[i]] = i < budget;
    }

    /// <summary>A new light elsewhere can leave fewer slots than torches still lit or fading: the worst ranked go dark at once. Returns how many stay lit.</summary>
    int DropOverBudget(int budget)
    {
        int lit = 0;
        for (int rank = 0; rank < _byRank.Length; rank++)
        {
            int torch = _byRank[rank];
            if (_strengths[torch] <= 0f) continue;
            if (lit < budget) lit++;
            else _strengths[torch] = 0f;
        }
        return lit;
    }

    /// <summary>A chosen torch brightens; an unlit one only starts when a fading torch has given up its slot.</summary>
    void FadeInChosen(int budget, float step, int lit)
    {
        for (int rank = 0; rank < _byRank.Length; rank++)
        {
            int torch = _byRank[rank];
            if (!_chosen[torch] || step <= 0f) continue;
            if (_strengths[torch] <= 0f)
            {
                if (lit >= budget) continue;
                lit++;
            }
            _strengths[torch] = Math.Min(1f, _strengths[torch] + step);
        }
    }
}
