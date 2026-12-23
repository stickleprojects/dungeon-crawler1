using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Game.Client;

public sealed partial class LookGame
{
    FrameStats? _frameStats; long _lastFrameTimestamp; int _ticksSinceFrame; string _fpsText = "";

    int _traceFrame;
    System.IO.StreamWriter? _traceWriter;
    Color[]? _prevStrip;

    double _lastDrawMs, _prevDrawMs; float _prevEffectiveOx, _prevEffectiveOy; bool _havePrevEffective;
    (float X, float Z)[]? _torchPoints;
    (float X, float Z)[] TorchPoints => _torchPoints ??= _torches.Select(t => (t.TileX + 0.5f, t.TileZ + 0.5f)).ToArray();

    /// <summary>Frame statistics (intent extra log / DC_LOG=1, and the fps overlay): once per second one FRAMES line.</summary>
    void RecordFrame(long drawStart)
    {
        if (_shotPrefix != null || Options.TuneMode) return;
        if (Options.StressMode) RecordStress(drawStart);
        if (Options.CamLog)
        {
            var hr = RenderPos(_world.Hero); var hpi = ProjI(hr.X, 0, hr.Z);
            Console.WriteLine($"CAM {_cam.PhysX(_cam.Ox)} {_cam.PhysY(_cam.Oy)} {_cam.PhysX(hpi.X)} {_cam.PhysY(hpi.Y)} lag {HeroLag().X * _scale:F1} {HeroLag().Y * _scale:F1} t {System.Diagnostics.Stopwatch.GetTimestamp() * 1000 / System.Diagnostics.Stopwatch.Frequency}");
        }
        if (!(Options.LogCommands || Options.ShowFps)) return;
        _frameStats ??= new FrameStats();
        long now = drawStart;
        if (_lastFrameTimestamp != 0)
        {
            double ms = (now - _lastFrameTimestamp) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            float cd = _havePrevEffective ? MathF.Max(MathF.Abs(_cam.EffOx - _prevEffectiveOx), MathF.Abs(_cam.EffOy - _prevEffectiveOy)) : 0f;
            _frameStats.Add(ms, _ticksSinceFrame, cd, _prevDrawMs);
            if (_frameStats.Due)
            {
                var h = _world.Hero.Pos;
                float nd = FrameStats.NearestDistance(h.X, h.Z, TorchPoints);
                string extra = string.Format(System.Globalization.CultureInfo.InvariantCulture, "hero ({0:F1},{1:F1}) torchDist {2:F1} fireball {3} shift {4},{5}", h.X, h.Z, nd, _world.Fireballs.Count > 0 ? 1 : 0, _cam.ShiftX, _cam.ShiftY);
                _fpsText = FrameStats.Overlay(_frameStats.AvgMs, _frameStats.WorstMs);
                if (Options.LogCommands) Console.WriteLine(_frameStats.TakeLine(extra)); else _frameStats.TakeLine(extra);
            }
        }
        _lastFrameTimestamp = now; _ticksSinceFrame = 0; _prevEffectiveOx = _cam.EffOx; _prevEffectiveOy = _cam.EffOy; _havePrevEffective = true; _prevDrawMs = _lastDrawMs;
    }

    // ---- stress run ----
    readonly RunSummary _stressSummary = new();
    long _stressStartTimestamp, _stressLastTimestamp; bool _stressDone;
    double _tickMsSinceFrame, _sceneMs;
    string StressInfoText() => $"lights={Options.Stress!.Value.Lights} enemies={Options.Stress!.Value.Enemies} height={Options.InternalHeight} load={Options.StressLoad} scale={_scale} shadowCasters={_shadowCasterCount}/{_world.Entities.Count(e => e.IsAlive)} {StressInfo.MapKeys(Rooms.StressMap, StressWorld.Room)} warmup={Options.StressWarmup.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

    /// <summary>Per frame: after the warm-up, collect frame interval, Draw CPU, tick CPU and scene-build CPU; after Options.StressSeconds print the STRESS_SUMMARY line once.</summary>
    void RecordStress(long now)
    {
        double toMs = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (_stressStartTimestamp == 0) { _stressStartTimestamp = now; Console.WriteLine("STRESS_START " + StressInfoText()); }
        else if (!_stressDone)
        {
            double sinceStart = (now - _stressStartTimestamp) * toMs / 1000.0;
            if (sinceStart >= Options.StressWarmup)
            {
                _stressSummary.Add((now - _stressLastTimestamp) * toMs, _prevDrawMs, _tickMsSinceFrame, _sceneMs);
                if (sinceStart >= Options.StressWarmup + Options.StressSeconds)
                {
                    _stressDone = true;
                    var r = _stressSummary.Compute();
                    Console.WriteLine(r.Line(StressInfoText()));
                    _fpsText = string.Format(System.Globalization.CultureInfo.InvariantCulture, "DONE AVG {0:F1} WORST {1:F1}", r.AvgMs, r.WorstMs);
                }
            }
        }
        _stressLastTimestamp = now; _tickMsSinceFrame = 0;
    }

    World NewWorld() => Options.Stress.HasValue ? StressWorld.Create(Options.Stress.Value) : new World(_loadedMap.ToSetup(Rooms.Seed));
    readonly StressBot _stressBot = new();

    void AddStressLights(List<Vector3> pos, List<Vector3> col, float tickF)
    {
        var hero = RenderPos(_world.Hero);
        float t = tickF * GameConfig.TickSeconds;
        for (int i = 0; i < Options.Stress!.Value.Lights; i++)
        {
            var (x, y, z) = StressLights.Position(i, Options.Stress!.Value.Lights, hero.X, hero.Z, t);
            var (r, g, b) = StressLights.Colour(i);
            pos.Add(ToScene(x, y, z)); col.Add(new Vector3(r, g, b));
        }
    }

    void DrawFps(int bw)
    {
        int sc = Math.Max(2, (int)MathF.Round(Options.Density));
        int tw = _fpsText.Length * (PixelFont.W + 1) * sc;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        int x = (bw - tw) / 2, y = Options.SafeTop + 2;
        _spriteBatch.Draw(_pixel, new Rectangle(x - sc, y - sc, tw + 2 * sc, (PixelFont.H + 2) * sc), new Color(0, 0, 0, 150));
        PixelFont.Draw(_spriteBatch, _pixel, _fpsText, x, y, sc, Color.White);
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
        int tick = _world.TickCount;
        const int rows = 36;
        var strip = new Color[_internalWidth * rows];
        _colour.GetData(0, new Rectangle(0, 0, _internalWidth, rows), strip, 0, strip.Length);
        int bdx = 0, bdy = 0;
        if (_prevStrip != null)
        {
            long best = long.MaxValue;
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    long err = 0;
                    for (int y = 6; y < rows - 6; y++)
                        for (int x = 6; x < _internalWidth - 6; x++)
                            if (strip[y * _internalWidth + x] != _prevStrip[(y - dy) * _internalWidth + (x - dx)]) err++;
                    if (err < best) { best = err; bdx = dx; bdy = dy; }
                }
        }
        _prevStrip = strip;
        // torch-pool pixels: a window on the lit target around the first torch flame, compared with the previous frame
        var tp = ProjI(_torches[0].TileX + 0.5f, 1.85f, _torches[0].TileZ + 1f);
        var win = Rectangle.Intersect(new Rectangle(tp.X - 36, tp.Y - 24, 72, 48), new Rectangle(0, 0, _internalWidth, InternalHeight));
        var lit = new Color[win.Width * win.Height];
        _lit.GetData(0, win, lit, 0, lit.Length);
        // band edges: pixels whose right or lower neighbour differs by more than 8% in luma; count edge pixels that appear or vanish
        var edge = new bool[lit.Length];
        static float Luma(Color c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B + 1f;
        for (int y = 0; y < win.Height - 1; y++)
            for (int x = 0; x < win.Width - 1; x++)
            {
                float l0 = Luma(lit[y * win.Width + x]), l1 = Luma(lit[y * win.Width + x + 1]), l2 = Luma(lit[(y + 1) * win.Width + x]);
                edge[y * win.Width + x] = MathF.Max(l0, l1) / MathF.Min(l0, l1) > 1.08f || MathF.Max(l0, l2) / MathF.Min(l0, l2) > 1.08f;
            }
        int changed = 0;
        if (_prevEdge != null && _prevEdge.Length == edge.Length)
            for (int i = 0; i < edge.Length; i++) if (edge[i] != _prevEdge[i]) changed++;
        _prevEdge = edge;
        var hp = Proj(RenderPos(_world.Hero).X, 0, RenderPos(_world.Hero).Z);
        if (tick >= 100 && tick <= 340)
            _traceWriter.WriteLine($"{_traceFrame},{tick},{_alpha:F1},{_cam.Ox:F0},{_cam.Oy:F0},{hp.X:F2},{hp.Y:F2},{bdx},{bdy},{changed},{_cam.PhysX(_cam.Ox):F0},{_cam.PhysY(_cam.Oy):F0},{_cam.PhysX(ProjI(RenderPos(_world.Hero).X, 0, RenderPos(_world.Hero).Z).X):F0},{_cam.PhysY(ProjI(RenderPos(_world.Hero).X, 0, RenderPos(_world.Hero).Z).Y):F0},{HeroLag().X:F3},{HeroLag().Y:F3}");
        if (tick > 340) { _traceWriter.Dispose(); Exit(); }
        GraphicsDevice.SetRenderTarget(null);
        base.Draw(gameTime);
    }
    bool[]? _prevEdge;
}
