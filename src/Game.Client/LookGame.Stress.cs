using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

public sealed partial class LookGame
{
    // ---------------- constants ----------------

    // FPS overlay (internal text drawn at physical resolution).
    const int FpsTextMinScale = 2;
    const int FpsTopPaddingPx = 2; // below the top safe inset
    const int FpsBackdropAlpha = 150; // of 255: dark enough to read white text over any room

    // Jitter trace: the ticks that are recorded, a window that is long enough to see the hero walk and turn.
    const int TraceFirstTick = 100;
    const int TraceLastTick = 340;

    // Wall scroll measurement: the best whole-pixel shift is searched within this many px either way, and the compare
    // skips a border so that the shifted rows still overlap.
    const int ScrollSearchRangePx = 4;
    const int ScrollCompareBorderPx = 6;

    // Torch pool measurement: a window of this size around the first torch's flame, on the lit target.
    const int TorchWindowWidthPx = 72;
    const int TorchWindowHeightPx = 48;
    const int TorchWindowHalfWidthPx = TorchWindowWidthPx / 2;
    const int TorchWindowHalfHeightPx = TorchWindowHeightPx / 2;
    // The trace torch point: the first torch's tile, 1 unit further in z than its centre (it ignores facing; ROADMAP).
    const float TraceTorchDepthOffsetUnits = 1f;
    // A pixel counts as a band edge when its neighbour is brighter or darker by more than 8% in luma.
    const float EdgeLumaRatio = 1.08f;
    // Luma weights (the usual 0.3, 0.59, 0.11 of RGB, summing to 1) and a floor of 1 so a black pixel never divides by zero.
    const float LumaRedWeight = 0.3f;
    const float LumaGreenWeight = 0.59f;
    const float LumaBlueWeight = 0.11f;
    const float LumaFloor = 1f;

    System.IO.StreamWriter? _traceWriter;
    Color[]? _prevStrip;
    bool[]? _prevEdge;

    World NewWorld() => Options.Stress.HasValue ? StressWorld.Create(Options.Stress.Value) : new World(_loadedMap.ToSetup(Rooms.Seed));
    readonly StressBot _stressBot = new();

    void AddStressLights(List<Vector3> positions, List<Vector3> colours, float fractionalTick)
    {
        var heroPos = RenderPos(_session.World.Hero);
        float seconds = fractionalTick * GameConfig.TickSeconds;
        for (int i = 0; i < Options.Stress!.Value.Lights; i++)
        {
            var (x, y, z) = StressLights.Position(i, Options.Stress!.Value.Lights, heroPos.X, heroPos.Z, seconds);
            var (red, green, blue) = StressLights.Colour(i);
            positions.Add(ToScene(x, y, z));
            colours.Add(new Vector3(red, green, blue));
        }
    }

    void DrawFps(int backBufferWidth)
    {
        int textScale = Math.Max(FpsTextMinScale, (int)MathF.Round(Options.Density));
        int textWidth = _recorder.FpsText.Length * (PixelFont.W + 1) * textScale;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        int x = (backBufferWidth - textWidth) / 2;
        int y = Options.SafeTop + FpsTopPaddingPx;
        // The backdrop pads the text by one text pixel (textScale px) on every side.
        _spriteBatch.Draw(_pixel, new Rectangle(x - textScale, y - textScale, textWidth + 2 * textScale, (PixelFont.H + 2) * textScale), new Color(0, 0, 0, FpsBackdropAlpha));
        PixelFont.Draw(_spriteBatch, _pixel, _recorder.FpsText, x, y, textScale, Color.White);
        _spriteBatch.End();
    }

    // Trial aid: per display frame, the camera origin, the hero's screen position, the measured scroll of the far wall
    // (best whole-pixel shift of the top rows of the colour target against the previous frame) and the torch-pool pixels.
    void RecordJitterFrame(GameTime gameTime)
    {
        if (_traceWriter == null)
        {
            _traceWriter = new System.IO.StreamWriter(Options.JitterTrace!);
            _traceWriter.WriteLine("frame,tick,alpha,ox,oy,hero_x,hero_y,scroll_dx,scroll_dy,torch_edge_moved_px,origin_phys_x,origin_phys_y,hero_phys_x,hero_phys_y,lag_x_internal,lag_y_internal");
        }
        int tick = _session.World.TickCount;
        var (scrollDx, scrollDy) = MeasureWallScroll();
        int torchEdgesMoved = CountTorchEdgesMoved();
        var heroPos = RenderPos(_session.World.Hero);
        var heroScreen = _cam.Proj(heroPos.X, 0, heroPos.Z);
        var heroFeet = _cam.ProjI(heroPos.X, 0, heroPos.Z);
        var lag = HeroLag();
        if (tick >= TraceFirstTick && tick <= TraceLastTick)
            _traceWriter.WriteLine($"{_cadence.TraceFrame},{tick},{_cadence.Alpha:F1},{_cam.Ox:F0},{_cam.Oy:F0},{heroScreen.X:F2},{heroScreen.Y:F2},{scrollDx},{scrollDy},{torchEdgesMoved},{_cam.PhysX(_cam.Ox):F0},{_cam.PhysY(_cam.Oy):F0},{_cam.PhysX(heroFeet.X):F0},{_cam.PhysY(heroFeet.Y):F0},{lag.X:F3},{lag.Y:F3}");
        if (tick > TraceLastTick)
        {
            _traceWriter.Dispose();
            Exit();
        }
        GraphicsDevice.SetRenderTarget(null);
        base.Draw(gameTime);
    }

    /// <summary>The whole-pixel shift (within 4 px) that best matches the top rows of the colour target to the previous frame's.</summary>
    (int Dx, int Dy) MeasureWallScroll()
    {
        const int stripRows = 36; // the top rows of the colour target show the far wall, which scrolls with the camera
        var strip = new Color[_internalWidth * stripRows];
        _colour.GetData(0, new Rectangle(0, 0, _internalWidth, stripRows), strip, 0, strip.Length);
        int bestDx = 0;
        int bestDy = 0;
        if (_prevStrip != null)
        {
            long bestErrors = long.MaxValue;
            for (int dy = -ScrollSearchRangePx; dy <= ScrollSearchRangePx; dy++)
            {
                for (int dx = -ScrollSearchRangePx; dx <= ScrollSearchRangePx; dx++)
                {
                    long errors = 0;
                    for (int y = ScrollCompareBorderPx; y < stripRows - ScrollCompareBorderPx; y++)
                    {
                        for (int x = ScrollCompareBorderPx; x < _internalWidth - ScrollCompareBorderPx; x++)
                        {
                            if (strip[y * _internalWidth + x] != _prevStrip[(y - dy) * _internalWidth + (x - dx)]) errors++;
                        }
                    }
                    if (errors >= bestErrors) continue;
                    bestErrors = errors;
                    bestDx = dx;
                    bestDy = dy;
                }
            }
        }
        _prevStrip = strip;
        return (bestDx, bestDy);
    }

    /// <summary>Torch-pool pixels: a window on the lit target around the first torch flame, compared with the previous frame.</summary>
    int CountTorchEdgesMoved()
    {
        var flame = _cam.ProjI(_torches[0].TileX + TileCentreUnits, TorchFlameHeightUnits, _torches[0].TileZ + TraceTorchDepthOffsetUnits);
        var window = Rectangle.Intersect(new Rectangle(flame.X - TorchWindowHalfWidthPx, flame.Y - TorchWindowHalfHeightPx, TorchWindowWidthPx, TorchWindowHeightPx), new Rectangle(0, 0, _internalWidth, InternalHeight));
        var litPixels = new Color[window.Width * window.Height];
        _lit.GetData(0, window, litPixels, 0, litPixels.Length);
        // Band edges: pixels whose right or lower neighbour differs by more than EdgeLumaRatio in luma; count edge pixels that appear or vanish.
        var edge = new bool[litPixels.Length];
        for (int y = 0; y < window.Height - 1; y++)
        {
            for (int x = 0; x < window.Width - 1; x++)
            {
                float luma = Luma(litPixels[y * window.Width + x]);
                float lumaRight = Luma(litPixels[y * window.Width + x + 1]);
                float lumaBelow = Luma(litPixels[(y + 1) * window.Width + x]);
                edge[y * window.Width + x] = MathF.Max(luma, lumaRight) / MathF.Min(luma, lumaRight) > EdgeLumaRatio || MathF.Max(luma, lumaBelow) / MathF.Min(luma, lumaBelow) > EdgeLumaRatio;
            }
        }
        int moved = 0;
        if (_prevEdge != null && _prevEdge.Length == edge.Length)
        {
            for (int i = 0; i < edge.Length; i++)
            {
                if (edge[i] != _prevEdge[i]) moved++;
            }
        }
        _prevEdge = edge;
        return moved;
    }

    static float Luma(Color colour) => LumaRedWeight * colour.R + LumaGreenWeight * colour.G + LumaBlueWeight * colour.B + LumaFloor;
}
