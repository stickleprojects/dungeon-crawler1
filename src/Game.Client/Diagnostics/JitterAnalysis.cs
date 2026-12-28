using System;
using System.IO;
using Game.Client.Rendering;

namespace Game.Client.Diagnostics;

/// <summary>
/// The jitter trace's measurements and its CSV: how far the far wall scrolled between two display frames, how many pixels of the torch's
/// light bands moved, and one row per frame. It works on packed pixels (<c>uint</c>, red in the low byte, then green, then blue: MonoGame's
/// <c>Color.PackedValue</c> layout), so it needs no graphics types; the scene targets read the pixels back from the GPU.
/// </summary>
public sealed class JitterAnalysis
{
    /// <summary>Rows of the colour target that are compared: the top rows show the far wall, which scrolls with the camera.</summary>
    public const int StripRows = 36;
    /// <summary>The first and last world tick that get a row: a window long enough to see the hero walk and turn.</summary>
    public const int FirstRowTick = 100;
    public const int LastRowTick = 340;
    /// <summary>The CSV header; the columns follow <see cref="JitterRow"/>.</summary>
    public const string Header = "frame,tick,alpha,ox,oy,hero_x,hero_y,scroll_dx,scroll_dy,torch_edge_moved_px,origin_phys_x,origin_phys_y,hero_phys_x,hero_phys_y,lag_x_internal,lag_y_internal";

    // Wall scroll measurement: the best whole-pixel shift is searched within this many px either way, and the compare
    // skips a border so that the shifted rows still overlap.
    const int ScrollSearchRangePx = 4;
    const int ScrollCompareBorderPx = 6;

    // Torch pool measurement: a window of this size around the first torch's flame, on the lit target.
    const int TorchWindowWidthPx = 72;
    const int TorchWindowHeightPx = 48;
    const int TorchWindowHalfWidthPx = TorchWindowWidthPx / 2;
    const int TorchWindowHalfHeightPx = TorchWindowHeightPx / 2;
    // A pixel counts as a band edge when its neighbour is brighter or darker by more than 8% in luma.
    const float EdgeLumaRatio = 1.08f;
    // Luma weights (the usual 0.3, 0.59, 0.11 of RGB, summing to 1) and a floor of 1 so a black pixel never divides by zero.
    const float LumaRedWeight = 0.3f;
    const float LumaGreenWeight = 0.59f;
    const float LumaBlueWeight = 0.11f;
    const float LumaFloor = 1f;
    // Where each channel sits in a packed pixel.
    const int ByteMask = 0xFF;
    const int GreenShift = 8;
    const int BlueShift = 16;

    readonly TextWriter _writer;
    readonly int _internalWidth;
    readonly int _internalHeight;
    uint[]? _previousStrip;
    bool[]? _previousEdge;

    /// <summary>Writes the CSV header to <paramref name="writer"/> at once; <see cref="Finish"/> closes it.</summary>
    public JitterAnalysis(TextWriter writer, int internalWidth, int internalHeight)
    {
        _writer = writer;
        _internalWidth = internalWidth;
        _internalHeight = internalHeight;
        _writer.WriteLine(Header);
    }

    /// <summary>The whole-pixel shift (within 4 px) that best matches the top rows of the colour target to the previous frame's; (0, 0) on the first frame.</summary>
    public (int Dx, int Dy) MeasureWallScroll(uint[] strip)
    {
        if (strip.Length != _internalWidth * StripRows) throw new ArgumentException($"the strip must be {StripRows} rows of {_internalWidth} pixels ({_internalWidth * StripRows}), not {strip.Length}", nameof(strip));
        int bestDx = 0;
        int bestDy = 0;
        if (_previousStrip != null)
        {
            long bestErrors = long.MaxValue;
            for (int dy = -ScrollSearchRangePx; dy <= ScrollSearchRangePx; dy++)
            {
                for (int dx = -ScrollSearchRangePx; dx <= ScrollSearchRangePx; dx++)
                {
                    long errors = ErrorsAtShift(strip, _previousStrip, dx, dy);
                    if (errors >= bestErrors) continue;
                    bestErrors = errors;
                    bestDx = dx;
                    bestDy = dy;
                }
            }
        }
        _previousStrip = strip;
        return (bestDx, bestDy);
    }

    long ErrorsAtShift(uint[] strip, uint[] previous, int dx, int dy)
    {
        long errors = 0;
        for (int y = ScrollCompareBorderPx; y < StripRows - ScrollCompareBorderPx; y++)
        {
            for (int x = ScrollCompareBorderPx; x < _internalWidth - ScrollCompareBorderPx; x++)
            {
                if (strip[y * _internalWidth + x] != previous[(y - dy) * _internalWidth + (x - dx)]) errors++;
            }
        }
        return errors;
    }

    /// <summary>The part of the lit target to read back around a torch flame: a window centred on it, clipped to the target (empty when the flame is far outside).</summary>
    public PxRect TorchWindow(int flameX, int flameY)
    {
        var wanted = new PxRect(flameX - TorchWindowHalfWidthPx, flameY - TorchWindowHalfHeightPx, TorchWindowWidthPx, TorchWindowHeightPx);
        return PxRect.Intersect(wanted, new PxRect(0, 0, _internalWidth, _internalHeight));
    }

    /// <summary>
    /// Torch-pool pixels: the band edges in <paramref name="pixels"/> (the window, row by row) that appeared or vanished since the previous call.
    /// An edge pixel is one whose right or lower neighbour differs by more than 8% in luma. 0 on the first call and when the window changed size.
    /// </summary>
    public int CountTorchEdgesMoved(uint[] pixels, PxRect window)
    {
        if (pixels.Length != window.W * window.H) throw new ArgumentException($"the window is {window.W} x {window.H} ({window.W * window.H}) but {pixels.Length} pixels were given", nameof(pixels));
        var edge = new bool[pixels.Length];
        for (int y = 0; y < window.H - 1; y++)
        {
            for (int x = 0; x < window.W - 1; x++)
            {
                float luma = Luma(pixels[y * window.W + x]);
                float lumaRight = Luma(pixels[y * window.W + x + 1]);
                float lumaBelow = Luma(pixels[(y + 1) * window.W + x]);
                edge[y * window.W + x] = MathF.Max(luma, lumaRight) / MathF.Min(luma, lumaRight) > EdgeLumaRatio || MathF.Max(luma, lumaBelow) / MathF.Min(luma, lumaBelow) > EdgeLumaRatio;
            }
        }
        int moved = 0;
        if (_previousEdge != null && _previousEdge.Length == edge.Length)
        {
            for (int i = 0; i < edge.Length; i++)
            {
                if (edge[i] != _previousEdge[i]) moved++;
            }
        }
        _previousEdge = edge;
        return moved;
    }

    /// <summary>Writes the row when its tick is inside the recorded window, and does nothing otherwise.</summary>
    public void WriteRow(JitterRow row)
    {
        if (row.Tick < FirstRowTick || row.Tick > LastRowTick) return;
        _writer.WriteLine($"{row.Frame},{row.Tick},{row.Alpha:F1},{row.OriginX:F0},{row.OriginY:F0},{row.HeroScreenX:F2},{row.HeroScreenY:F2},{row.ScrollDx},{row.ScrollDy},{row.TorchEdgesMoved},{row.OriginPhysicalX:F0},{row.OriginPhysicalY:F0},{row.HeroPhysicalX:F0},{row.HeroPhysicalY:F0},{row.LagX:F3},{row.LagY:F3}");
    }

    /// <summary>True once the trace is past its last recorded tick, so the run can end.</summary>
    public static bool IsPastLastRow(int tick) => tick > LastRowTick;

    /// <summary>Closes the CSV.</summary>
    public void Finish() => _writer.Dispose();

    static float Luma(uint pixel)
    {
        int red = (int)(pixel & ByteMask);
        int green = (int)((pixel >> GreenShift) & ByteMask);
        int blue = (int)((pixel >> BlueShift) & ByteMask);
        return LumaRedWeight * red + LumaGreenWeight * green + LumaBlueWeight * blue + LumaFloor;
    }
}
