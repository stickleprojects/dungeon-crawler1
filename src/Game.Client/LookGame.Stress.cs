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

    // The trace torch point: the first torch's tile, 1 unit further in z than its centre (it ignores facing; ROADMAP).
    const float TraceTorchDepthOffsetUnits = 1f;

    JitterAnalysis? _jitter; // made on the first trace frame, after that frame is drawn, as the trace file always was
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
        _jitter ??= new JitterAnalysis(_fileSystem.File.CreateText(Options.JitterTrace!), _internalWidth, InternalHeight);
        int tick = _session.World.TickCount;
        var (scrollDx, scrollDy) = _jitter.MeasureWallScroll(ReadColourStrip());
        int torchEdgesMoved = CountTorchEdgesMoved();
        var heroPos = RenderPos(_session.World.Hero);
        var heroScreen = _cam.Proj(heroPos.X, 0, heroPos.Z);
        var heroFeet = _cam.ProjI(heroPos.X, 0, heroPos.Z);
        var lag = HeroLag();
        _jitter.WriteRow(new JitterRow(_cadence.TraceFrame, tick, _cadence.Alpha, _cam.Ox, _cam.Oy, heroScreen.X, heroScreen.Y, scrollDx, scrollDy, torchEdgesMoved,
            _cam.PhysX(_cam.Ox), _cam.PhysY(_cam.Oy), _cam.PhysX(heroFeet.X), _cam.PhysY(heroFeet.Y), lag.X, lag.Y));
        if (JitterAnalysis.IsPastLastRow(tick))
        {
            _jitter.Finish();
            Exit();
        }
        GraphicsDevice.SetRenderTarget(null);
        base.Draw(gameTime);
    }

    /// <summary>The top rows of the colour target as packed pixels.</summary>
    uint[] ReadColourStrip()
    {
        var strip = new Color[_internalWidth * JitterAnalysis.StripRows];
        _colour.GetData(0, new Rectangle(0, 0, _internalWidth, JitterAnalysis.StripRows), strip, 0, strip.Length);
        return strip.Select(colour => colour.PackedValue).ToArray();
    }

    /// <summary>Torch-pool pixels: a window on the lit target around the first torch flame, compared with the previous frame.</summary>
    int CountTorchEdgesMoved()
    {
        var flame = _cam.ProjI(_torches[0].TileX + TileCentreUnits, TorchFlameHeightUnits, _torches[0].TileZ + TraceTorchDepthOffsetUnits);
        var window = _jitter!.TorchWindow(flame.X, flame.Y);
        var litPixels = new Color[window.W * window.H];
        _lit.GetData(0, new Rectangle(window.X, window.Y, window.W, window.H), litPixels, 0, litPixels.Length);
        return _jitter.CountTorchEdgesMoved(litPixels.Select(colour => colour.PackedValue).ToArray(), window);
    }
}
