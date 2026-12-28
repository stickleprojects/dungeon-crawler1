using System;
using System.Collections.Generic;

namespace Game.Client.Rendering.Overlay;

/// <summary>Packs pictures side by side, with a dark gap between them, into one picture for a texture, and says where each one went.</summary>
public sealed class MaskStrip
{
    /// <summary>Unlit columns after each picture, so a sample that drifts over an edge reads nothing rather than the next picture.</summary>
    public const int GapPx = 1;

    readonly IReadOnlyList<PixelMask> _masks;
    readonly PxRect[] _regions;

    public MaskStrip(IReadOnlyList<PixelMask> masks)
    {
        _masks = masks;
        _regions = new PxRect[masks.Count];
        for (int i = 0; i < masks.Count; i++)
        {
            _regions[i] = new PxRect(Width, 0, masks[i].Width, masks[i].Height);
            Width += masks[i].Width + GapPx;
            Height = Math.Max(Height, masks[i].Height);
        }
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>Where the picture at this index of the constructor's list is.</summary>
    public PxRect Region(int index) => _regions[index];

    /// <summary>The whole strip, row by row: true where a pixel is lit.</summary>
    public bool[] Pixels()
    {
        var pixels = new bool[Width * Height];
        for (int i = 0; i < _masks.Count; i++)
        {
            for (int y = 0; y < _masks[i].Height; y++)
            {
                for (int x = 0; x < _masks[i].Width; x++) pixels[y * Width + _regions[i].X + x] = _masks[i][x, y];
            }
        }
        return pixels;
    }
}
