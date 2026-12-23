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

/// <summary>
/// Milestone 3: the lit room. Colour, normal and height are drawn in separate passes into low-res targets
/// (no multiple render targets on Android), a light pass shades them, glows are added, and the result is
/// scaled up by a whole number with point sampling. Reads state from Core; holds no game rules.
/// </summary>
public sealed partial class LookGame : Microsoft.Xna.Framework.Game
{
    static int InternalHeight => Options.InternalHeight;

    readonly string? _shotPrefix;
    readonly bool _debugPasses;
    SpriteBatch _spriteBatch = null!;
    Effect _spriteEffect = null!, _litEffect = null!;
    Sheets _sheets = null!;
    RenderTarget2D _colour = null!, _normal = null!, _height = null!, _lit = null!;
    Texture2D _tiles = null!, _fireball = null!, _fireballTrail = null!, _flame = null!, _burst = null!, _flash = null!, _pixel = null!;
    int _internalWidth = 256, _scale = 4;
    readonly Camera _cam = new();
    Hud _hud = null!;
    /// <summary>Pixels per world unit; the sprite JSON sets it, and the camera holds it.</summary>
    float Ppu => _cam.Ppu;
    // Scales effects whose size is given in pixels (glows, flames) to the sprite scale.
    float _pixelEffectScale = 14f / 40f;

    World _world = null!;
    Anim _anim = null!;
    readonly List<Impact> _impacts = new();
    double _tickAccumulatorSeconds;
    bool _drawn;
    int _shotIndex;
    float _alpha;
    // Smooth presentation (live demo and the jitter trace): interpolated entity positions, a float smoothed camera and the
    // torch flicker applied after the brightness quantisation. Screenshot and tune modes keep the old look (pixel-identical).
    bool Smooth => !Options.LegacyLook && ((_shotPrefix == null && !Options.TuneMode) || Options.JitterTrace != null);
    // Sub-pixel camera: in the smooth modes the targets have a 1 px margin on every side; the scene is drawn with the whole-pixel
    // origin as before and Present shifts the picture by the remainder, rounded to whole PHYSICAL pixels (0..scale/2), so every
    // internal pixel stays scale px wide and crisp. Screenshot and tune modes have no margin and no shift.
    int Margin => Smooth ? 1 : 0;
    int RenderTargetWidth => _internalWidth + 2 * Margin;
    int RenderTargetHeight => InternalHeight + 2 * Margin;
    /// <summary>The hero's offset from where the camera would hold him, in internal px (0 = locked on him; the enemy lean shows here too).</summary>
    (float X, float Y) HeroLag() { var h = RenderPos(_world.Hero); return _cam.Lag(h.X, h.Z); }
    int _shadowCasterCount;    // casters sent to the shader this frame
    readonly Dictionary<int, Vec3> _prevPos = new();
    float _frameSeconds = 1f / 60f;

    record struct Impact(Vector3 Map, int Tick, bool Wall);

    readonly record struct Torch(int TileX, int TileZ, Vector2 FaceDir); // FaceDir: map direction the torch faces

    static readonly Torch[] NoTorches = Array.Empty<Torch>();
    static Torch[] TorchesOf(LoadedMap map) => map.Objects.Where(o => o.Type == MapObjectTypes.Torch)
        .Select(o => { var d = o.Facing.Direction(); return new Torch((int)MathF.Floor(o.Pos.X), (int)MathF.Floor(o.Pos.Z), new Vector2(d.X, d.Z)); }).ToArray();
    readonly LoadedMap _loadedMap;
    readonly Torch[] _torches;
    Torch[] ActiveTorches => Options.StressMode ? NoTorches : _torches;
    // lighting: light = ambient + sum(colour * max(0, n.l) / (1 + Atten * d^2) * shadow), then stepped to Levels
    static readonly Vector3 TorchCol = new(3.2f, 1.6f, 0.65f), FireCol = new(4.0f, 1.7f, 0.5f);
    KeyboardState _keyboard, _keyboardPrev;
    static int[] ShotTicks => Options.ShotTickOverride ?? FixedScene.ShotTicks;

    public LookGame(string? shotPrefix = null, bool debugPasses = false)
    {
        _shotPrefix = shotPrefix; _debugPasses = debugPasses;
        _loadedMap = Rooms.Load(Options.MapFile ?? (UseFixedScene ? Rooms.ScreenshotMap : Rooms.LiveMap));
        _torches = TorchesOf(_loadedMap);
        // Screenshots keep the old 1024-wide window (reference images). A live desktop window gets the phone's shape (2340 x 1080
        // = 390 internal px wide at height 176), so it shows the same amount of room as the phone and not a narrower, more zoomed view.
        int winH = InternalHeight * Math.Max(1, (int)MathF.Round(704f / InternalHeight));
        int winW = shotPrefix != null ? 1024 : (int)(390f * InternalHeight / 176f) * (winH / InternalHeight);
        _ = new GraphicsDeviceManager(this) { // registers itself with the game; nothing else needs to read it
            PreferredBackBufferWidth = Options.WindowSize?.X ?? winW, PreferredBackBufferHeight = Options.WindowSize?.Y ?? winH };
        IsMouseVisible = true; // desktop: draw the pointer (Android ignores it)
        IsFixedTimeStep = shotPrefix == null;
        Content.RootDirectory = "Content";
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _spriteEffect = Content.Load<Effect>("Sprite");
        _litEffect = Content.Load<Effect>("Lit");
        _sheets = new Sheets(Content);
        _cam.Ppu = _sheets.Ppu; _pixelEffectScale = Ppu / 40f;
        _world = NewWorld();
        _anim = new Anim(_sheets);
        if (Options.TuneMode) IsFixedTimeStep = true;

        _tiles = new Texture2D(GraphicsDevice, _world.Map.Width, _world.Map.Depth);
        var td = new Color[_world.Map.Width * _world.Map.Depth];
        for (int z = 0; z < _world.Map.Depth; z++)
            for (int x = 0; x < _world.Map.Width; x++)
                td[z * _world.Map.Width + x] = new Color((byte)Math.Min(255, _world.Map.HeightAt(x, z) / 4f * 255f + 0.5f), 0, 0);
        _tiles.SetData(td);

        _fireball = Glow.Blob(GraphicsDevice, FireballSize, new[] { new Color(255, 250, 210, 255), new Color(255, 205, 80, 255), new Color(255, 125, 25, 255), new Color(190, 45, 10, 255) });
        _fireballTrail = Glow.Blob(GraphicsDevice, Math.Max(3, FireballSize * 3 / 4) | 1, new[] { new Color(255, 190, 70, 255), new Color(230, 100, 25, 255), new Color(140, 40, 10, 255) });
        _flash = Glow.Blob(GraphicsDevice, 33, new[] { new Color(255, 255, 235, 255), new Color(255, 230, 140, 220), new Color(255, 170, 60, 140) });
        _burst = Glow.Blob(GraphicsDevice, BurstSize, new[] { new Color(255, 230, 150, 200), new Color(255, 160, 50, 120), new Color(200, 80, 20, 70) });
        _flame = Glow.Flame(GraphicsDevice, _pixelEffectScale);
        _pixel = new Texture2D(GraphicsDevice, 1, 1); _pixel.SetData(new[] { Color.White });
        CreateTargets();
        _hud = new Hud(_spriteBatch, _pixel);
        InitPlay();
        if (Options.TuneSet == "file" && Options.TuneValues == null) { Options.TuneValues = TuneLogPath; Options.TuneSet = null; }
        if (Options.TuneValues != null && File.Exists(Options.TuneValues))
        {
            var last = File.ReadAllLines(Options.TuneValues).LastOrDefault(l => l.Trim().Length > 0 && !l.TrimStart().StartsWith("#"));
            if (last != null) foreach (var kv in last.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)) { var q = kv.Split('='); if (q.Length == 2) foreach (var a in _tune.All) if (a.Name == q[0]) a.Value = float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); }
        }
        if (Options.TuneSet != null) foreach (var kv in Options.TuneSet.Split(',')) { var q = kv.Split('='); foreach (var a in _tune.All) if (a.Name == q[0]) a.Value = float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); }
        if (Options.TuneMode && Options.TuneStartTick > 0) SetTick(Options.TuneStartTick);
    }

    int FireballSize => Math.Max(5, (int)MathF.Round(28 * _pixelEffectScale)) | 1; // about 10 px at 22 px characters
    int BurstSize => Math.Max(9, (int)MathF.Round(25 * _pixelEffectScale * 1.4f)) | 1;

    void CreateTargets()
    {
        int bw = GraphicsDevice.PresentationParameters.BackBufferWidth, bh = GraphicsDevice.PresentationParameters.BackBufferHeight;
        _scale = Math.Max(1, bh / InternalHeight);
        _internalWidth = Math.Max(64, bw / _scale);
        _colour?.Dispose(); _normal?.Dispose(); _height?.Dispose(); _lit?.Dispose();
        _cam.Configure(_cam.Ppu, _internalWidth, InternalHeight, _scale, Margin);
        _colour = new RenderTarget2D(GraphicsDevice, RenderTargetWidth, RenderTargetHeight, false, SurfaceFormat.Color, DepthFormat.None);
        _normal = new RenderTarget2D(GraphicsDevice, RenderTargetWidth, RenderTargetHeight, false, SurfaceFormat.Color, DepthFormat.None);
        _height = new RenderTarget2D(GraphicsDevice, RenderTargetWidth, RenderTargetHeight, false, SurfaceFormat.Color, DepthFormat.None);
        _lit = new RenderTarget2D(GraphicsDevice, RenderTargetWidth, RenderTargetHeight, false, SurfaceFormat.Color, DepthFormat.None);
    }

    // ---------------- simulation ----------------

    void StepWorld()
    {
        if (UseFixedScene) { foreach (var c in FixedScene.CommandsAt(_world.TickCount)) _world.Submit(c); }
        else PlayTick();
        _prevPos.Clear();
        _ticksSinceFrame++;
        foreach (var e in _world.Entities) _prevPos[e.Id] = e.Pos;
        _world.Tick();
        foreach (var e in _world.DrainEvents())
        {
            _anim.OnEvent(e);
            if (Playing) PlayEvent(e);
            if (_shotPrefix != null) Console.WriteLine($"EVENT t={e.Tick} {e.Kind} e={e.EntityId} amount={e.Amount} pos=({e.Pos.X:F1},{e.Pos.Y:F1},{e.Pos.Z:F1})");
            if (e.Kind is EventKind.FireballLanded or EventKind.FireballHitWall)
                _impacts.Add(new Impact(new Vector3(e.Pos.X, e.Pos.Y, e.Pos.Z), e.Tick, e.Kind == EventKind.FireballHitWall));
        }
        _impacts.RemoveAll(im => _world.TickCount - im.Tick > 10);
    }

    protected override void Update(GameTime gameTime)
    {
        if (Options.TuneMode) { UpdateTune(gameTime); base.Update(gameTime); return; }
        if (_shotPrefix != null)
        {
            if (Options.JitterTrace != null)
            {
                // two display frames per tick, like a 60 Hz window on a 30 Hz Core
                if (_drawn) { _traceFrame++; if (_traceFrame % 2 == 0) StepWorld(); _drawn = false; }
                _alpha = (_traceFrame % 2) * 0.5f;
            }
            else
            {
                if (_drawn) { StepWorld(); _drawn = false; } // one tick per drawn frame; the first frame shows tick 0
                _alpha = 0;
            }
        }
        else
        {
            // Pause the demo while the window is not in focus (it also stops burning CPU on a shared laptop).
            if (Options.LogCommands && _frames++ % 60 == 0) Console.WriteLine($"ACTIVE {IsActive} touches {TouchPanel.GetState().Count} mouse {Mouse.GetState().LeftButton}");
            if (!IsActive) { if (Playing) CancelPointer(); _alpha = (float)(_tickAccumulatorSeconds / GameConfig.TickSeconds); base.Update(gameTime); return; }
            // R restarts the demo from tick 0 (live demo only): a fresh World from the same setup.
            _keyboardPrev = _keyboard; _keyboard = Keyboard.GetState();
            if (WasPressed(Keys.R)) RestartPlay();
            if (Playing && !Options.StressMode) PollPointer();
            _tickAccumulatorSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            long tk0 = System.Diagnostics.Stopwatch.GetTimestamp();
            while (_tickAccumulatorSeconds >= GameConfig.TickSeconds) { StepWorld(); _tickAccumulatorSeconds -= GameConfig.TickSeconds; }
            _tickMsSinceFrame += (System.Diagnostics.Stopwatch.GetTimestamp() - tk0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            _alpha = (float)(_tickAccumulatorSeconds / GameConfig.TickSeconds);
        }
        base.Update(gameTime);
    }

    // ---------------- projection ----------------

    static Vector3 ToScene(float wx, float y, float wz) { var s = Camera.ToScene(wx, y, wz); return new Vector3(s.X, s.Y, s.Z); }

    (float X, float Y) Proj(float wx, float y, float wz) => _cam.Proj(wx, y, wz);

    (int X, int Y) ProjI(float wx, float y, float wz) => _cam.ProjI(wx, y, wz);

    /// <summary>Where an entity is drawn: between its previous and current tick position in the smooth modes, else its tick position.</summary>
    Vec3 RenderPos(Entity e)
    {
        if (!Smooth || !_prevPos.TryGetValue(e.Id, out var a)) return e.Pos;
        var b = e.Pos;
        float dx = b.X - a.X, dz = b.Z - a.Z;
        if (dx * dx + dz * dz > 4f) return b; // a jump (teleport), not a walk
        return new Vec3(a.X + dx * _alpha, a.Y + (b.Y - a.Y) * _alpha, a.Z + dz * _alpha);
    }

    void PlaceCamera()
    {
        float fx, fz;
        if (!Smooth)
        {
            var hero = _world.Hero.Pos;
            Vec3 other = hero;
            foreach (var e in _world.Entities) if (e.Kind == EntityKind.Banshee) { other = e.Pos; break; }
            fx = (hero.X + other.X) / 2; fz = (hero.Z + other.Z) / 2;
            if (Options.FocusOverride.HasValue) { fx = Options.FocusOverride.Value.X; fz = Options.FocusOverride.Value.Y; }
        }
        else
        {
            // locked on the interpolated hero position (no smoothing: the entities already move smoothly, and an eased camera only
            // lags behind him and creeps after he stops). Leaning towards a banshee uses a weight that eases only when she appears or dies.
            var h = RenderPos(_world.Hero);
            bool alive = false; Entity? banshee = null;
            foreach (var e in _world.Entities) if (e.Kind == EntityKind.Banshee) { banshee = e; alive = e.IsAlive; break; }
            var q = banshee != null ? RenderPos(banshee) : h;
            (float, float)? fo = Options.FocusOverride.HasValue ? (Options.FocusOverride.Value.X, Options.FocusOverride.Value.Y) : null;
            (fx, fz) = _cam.SmoothFocus(h.X, h.Z, banshee != null, alive, q.X, q.Z, _frameSeconds, Options.EnemyBias, Options.CamTau, fo);
        }
        _cam.Place(fx, fz, Smooth && !Options.NoSubpixel);
    }

    protected override void Draw(GameTime gameTime)
    {
        var pp = GraphicsDevice.PresentationParameters;
        if (pp.BackBufferHeight / InternalHeight != _scale || pp.BackBufferWidth / _scale != _internalWidth) CreateTargets();
        _drawn = true;
        long drawStart = System.Diagnostics.Stopwatch.GetTimestamp();
        _frameSeconds = Options.JitterTrace != null ? 1f / 60f : Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, 1f / 240f, 0.1f);
        float tickF = _world.TickCount + _alpha;
        PlaceCamera();
        RecordFrame(drawStart);
        long sceneStart = System.Diagnostics.Stopwatch.GetTimestamp();
        BuildScene(tickF);
        _sceneMs = (System.Diagnostics.Stopwatch.GetTimestamp() - sceneStart) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (Playing) BuildHitBoxes();
        DrawPass(_colour, "Colour", 0);
        DrawPass(_normal, "Normal", 1);
        DrawPass(_height, "Height", 2);
        LightPass(tickF);
        GraphicsDevice.SetRenderTarget(_lit);
        Overlays(tickF);
        if (Playing) PlayOverlay(tickF);

        Present(null, pp.BackBufferWidth, pp.BackBufferHeight);
        if (Playing) _hud.Draw(pp.BackBufferWidth, pp.BackBufferHeight, _world, HeroDead, ChestBanner);
        if (Options.ShowFps && _fpsText.Length > 0) DrawFps(pp.BackBufferWidth);
        if (_frameStats != null || Options.StressMode) _lastDrawMs = (System.Diagnostics.Stopwatch.GetTimestamp() - drawStart) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (Options.TuneMode)
        {
            _frames++;
            bool auto = Options.TuneAutoShot != null && _frames == 3;
            if (_shotRequested || auto)
            {
                _shotRequested = false;
                int sw = _internalWidth * _scale, sh = InternalHeight * _scale;
                using (var rt = new RenderTarget2D(GraphicsDevice, sw, sh, false, SurfaceFormat.Color, DepthFormat.None))
                {
                    Present(rt, sw, sh);
                    string path = Options.TuneAutoShot ?? "";
                    if (!auto) { do { path = $"screenshots/m3p/tune-{++_tuneShotCount}.png"; } while (File.Exists(path)); }
                    Save(rt, path);
                    if (auto) { GraphicsDevice.SetRenderTarget(rt); DrawTuneOverlay(); Save(rt, path.Replace(".png", "-overlay.png")); } // trial aid: the overlay as drawn
                }
                GraphicsDevice.SetRenderTarget(null);
                if (auto) Exit();
            }
            DrawTuneOverlay();
            base.Draw(gameTime);
            return;
        }

        if (Options.JitterTrace != null) { RecordJitterFrame(gameTime); return; }
        if (_shotPrefix != null && _shotIndex < ShotTicks.Length && ShotClock == ShotTicks[_shotIndex])
        {
            int sw = _internalWidth * _scale, sh = InternalHeight * _scale;
            using (var rt = new RenderTarget2D(GraphicsDevice, sw, sh, false, SurfaceFormat.Color, DepthFormat.None))
            {
                Present(rt, sw, sh);
                if (Playing) _hud.Draw(sw, sh, _world, HeroDead, ChestBanner);
                Save(rt, $"{_shotPrefix}-t{ShotClock:D3}.png");
                if (_debugPasses)
                {
                    Save(_colour, $"{_shotPrefix}-t{ShotClock:D3}-colour.png");
                    Save(_normal, $"{_shotPrefix}-t{ShotClock:D3}-normal.png");
                    Save(_height, $"{_shotPrefix}-t{ShotClock:D3}-height.png");
                }
            }
            GraphicsDevice.SetRenderTarget(null);
            _shotIndex++;
            if (_shotIndex >= ShotTicks.Length) Exit();
        }
        base.Draw(gameTime);
    }
}
