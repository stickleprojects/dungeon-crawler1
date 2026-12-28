using System;

namespace Game.Client.Diagnostics.Frames;

/// <summary>Adds up the <see cref="DrawProfile"/> of each sampled frame.</summary>
public sealed class DrawTotals
{
    static readonly DrawPart[] Parts = Enum.GetValues<DrawPart>();

    readonly double[] _partMs = new double[Parts.Length];
    int _frames;
    long _drawCalls, _sprites, _textures, _targets, _clears, _bytes, _worstBytes;
    int _gen0;

    public void Add(DrawProfile profile)
    {
        _frames++;
        foreach (var part in Parts) _partMs[(int)part] += profile.Parts.LastMs(part);
        var counts = profile.LastCounts;
        _drawCalls += counts.DrawCalls;
        _sprites += counts.Sprites;
        _textures += counts.Textures;
        _targets += counts.Targets;
        _clears += counts.Clears;
        _bytes += profile.Allocations.LastBytes;
        _worstBytes = Math.Max(_worstBytes, profile.Allocations.LastBytes);
        _gen0 += profile.Allocations.LastGen0Collections;
    }

    public DrawResult Compute() => new(
        Array.ConvertAll(_partMs, PerFrame),
        PerFrame(_drawCalls), PerFrame(_sprites), PerFrame(_textures), PerFrame(_targets), PerFrame(_clears),
        PerFrame(_bytes), _worstBytes, _gen0);

    double PerFrame(double total) => _frames == 0 ? 0 : total / _frames;

    double PerFrame(long total) => PerFrame((double)total);
}
