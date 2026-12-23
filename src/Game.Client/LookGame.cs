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
    const float Cos30 = 0.8660254f, Sin30 = 0.5f, Inv2 = 0.70710678f;
    public const int DefaultInternalHeight = 176;
    /// <summary>Internal render height in pixels: the one place the zoom is set (more pixels = more room, smaller upscale).</summary>
    public static int InternalHeight = DefaultInternalHeight;
    static int TargetH => InternalHeight;

    readonly GraphicsDeviceManager _gdm;
    readonly string? _shotPrefix;
    readonly bool _debugPasses;
    SpriteBatch _sb = null!;
    Effect _spriteFx = null!, _litFx = null!;
    Sheets _sheets = null!;
    RenderTarget2D _colour = null!, _normal = null!, _height = null!, _lit = null!;
    Texture2D _tiles = null!, _fireball = null!, _fireballTrail = null!, _flame = null!, _burst = null!, _flash = null!, _pixel = null!;
    int _w = 256, _scale = 4;
    float _ppu = 14f, _k = 14f / 40f; // pixels per world unit (from the sprite JSON); _k scales pixel-sized effects

    World _world = null!;
    Anim _anim = null!;
    readonly List<Impact> _impacts = new();
    double _acc;
    bool _drawn;
    int _shotIndex;
    float _alpha;
    float _ox, _oy;
    /// <summary>Trial aid (--jitter-trace &lt;csv&gt;, screenshot mode): replay the demo at 60 Hz display frames (two per tick) from tick 100 to 340 and write per-frame camera and scroll measurements.</summary>
    public static string? JitterTrace;
    /// <summary>Trial aid, with --jitter-trace: hold the torch flicker at 1 (to compare band edges with and without it).</summary>
    public static bool NoFlicker;
    // Smooth presentation (live demo and the jitter trace): interpolated entity positions, a float smoothed camera and the
    // torch flicker applied after the brightness quantisation. Screenshot and tune modes keep the old look (pixel-identical).
    bool Smooth => !LegacyLook && ((_shotPrefix == null && !TuneMode) || JitterTrace != null);
    /// <summary>Trial aid, with --jitter-trace: measure the old behaviour (midpoint camera, tick positions, flicker before quantisation).</summary>
    public static bool LegacyLook;
    /// <summary>Trial aid (--no-subpixel, intent extra "nosub"): keep the margin but do not shift the picture by the camera's sub-pixel remainder (the old whole-pixel stepping), to compare.</summary>
    public static bool NoSubpixel;
    /// <summary>Trial aid (intent extra camlog, desktop --camlog): one CAM line per displayed frame with the camera origin and the hero in physical px.</summary>
    public static bool CamLog;
    /// <summary>--fps / intent extra "fps": show average and worst frame time of the last second at the top centre.</summary>
    public static bool ShowFps;
    // Sub-pixel camera: in the smooth modes the targets have a 1 px margin on every side; the scene is drawn with the whole-pixel
    // origin as before and Present shifts the picture by the remainder, rounded to whole PHYSICAL pixels (0..scale/2), so every
    // internal pixel stays scale px wide and crisp. Screenshot and tune modes have no margin and no shift.
    int Margin => Smooth ? 1 : 0;
    int RtW => _w + 2 * Margin;
    int RtH => TargetH + 2 * Margin;
    float _oxf, _oyf;          // the exact (unrounded) camera origin in target px
    float _leanW;              // 0..1: how much of the enemy lean is applied (eased on a banshee appearing or dying only)
    /// <summary>The hero's offset from where the camera would hold him, in internal px (0 = locked on him; the enemy lean shows here too).</summary>
    Vector2 HeroLag()
    {
        var h = RenderPos(_world.Hero); var s = ToScene(h.X, 0, h.Z);
        return new Vector2(_oxf + s.X * _ppu - (_w / 2f + Margin), _oyf + (s.Z * Sin30) * _ppu - (TargetH * 0.64f + Margin));
    }
    int _shadowCasterCount;    // casters sent to the shader this frame
    int _shiftX, _shiftY;      // physical px
    float _effOx, _effOy;      // the camera origin as shown, in target px (whole origin plus shift / scale)
    FrameStats? _stats; long _lastStamp; int _ticksSince; string _fpsText = "";
    readonly Dictionary<int, Vec3> _prevPos = new();
    float _camX, _camZ; bool _camInit;
    float _frameDt = 1f / 60f;
    int _traceFrame;
    System.IO.StreamWriter? _traceOut;
    Color[]? _prevStrip;
    /// <summary>Trial aid (--cam-tau s, intent extra camtau): ease the camera towards its target with this time constant (the old behaviour used 0.18); 0 = locked on the hero (default).</summary>
    public static float CamTau;
    const float LeanSeconds = 0.4f; // seconds for the enemy lean to fade in or out
    /// <summary>Camera pull towards a living banshee as a share of the distance (--lean, intent extra "lean"). Default 0: with the camera locked on the hero, any lean makes him drift on screen at that share of his speed while he walks (measured on the phone: up to 30 physical px offset with 0.2).</summary>
    public static float EnemyBias = 0f;

    record struct Impact(Vector3 Map, int Tick, bool Wall);

    readonly record struct Torch(int TileX, int TileZ, Vector2 FaceDir); // FaceDir: map direction the torch faces

    /// <summary>Milestone 5: stress mode (intent extra stress=L:E, desktop --stress L:E). Null = the normal game.</summary>
    public static StressSpec? Stress;
    /// <summary>Stress mode: how many times the light pass is drawn (extra load=N, --load N); 1 = normal. Extra passes show how much spare GPU time there is.</summary>
    public static int StressLoad = 1;
    /// <summary>Stress probe: draw the extra lit passes additively so no pass is fully overdrawn (a driver could drop an opaque pass that is overwritten and never read). The picture saturates; use for timing only.</summary>
    public static bool LoadAdditive;
    /// <summary>Stress mode: seconds measured (after the warm-up) before the summary line.</summary>
    public static double StressSeconds = 60, StressWarmup = 5;
    static bool StressMode => Stress != null;
    static readonly Torch[] NoTorches = Array.Empty<Torch>();
    static Torch[] ActiveTorches => StressMode ? NoTorches : Torches;

    static readonly Torch[] Torches =
    {
        new(4, 0, new Vector2(0, 1)),   // on the z = 0 wall, facing +z
        new(0, 4, new Vector2(1, 0)),   // on the x = 0 wall, facing +x
    };
    /// <summary>Which of the 8 torch directions faces the room; found by looking at screenshots.</summary>
    public static int TorchDirOffset = 1;
    // lighting: light = ambient + sum(colour * max(0, n.l) / (1 + Atten * d^2) * shadow), then stepped to Levels
    static readonly Vector3 TorchCol = new(3.2f, 1.6f, 0.65f), FireCol = new(4.0f, 1.7f, 0.5f);
    // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
    readonly Tune _t = new();
    /// <summary>Live tuning mode (--tune): frozen scene, parameter overlay, keyboard control.</summary>
    public static bool TuneMode;
    /// <summary>Trial aid for checking tune mode headless: save the final image here on the third frame and exit.</summary>
    public static string? TuneAutoShot;
    public static int TuneStartTick;
    /// <summary>Trial aid: start values, e.g. "hero_rim_gain=2,banshee_inner_dark=0.5".</summary>
    public static string? TuneSet;
    /// <summary>--tune-values &lt;path&gt;: start from the last key=value line of that file (as written by the P key).</summary>
    public static string? TuneValues;
    /// <summary>The tune mode's append-only log (P key); --tune-set file reads its last line. Relative to the working directory (the repo root).</summary>
    const string TuneLogPath = "tools/tune/tune-values.txt";
    int _sel, _frames, _tuneTick, _tuneShots;
    KeyboardState _kb, _kbPrev;
    double _repeat;
    bool _wantShot;
    /// <summary>Trial aids: look at this map point instead of following the action; stop after these ticks.</summary>
    public static Vector2? FocusOverride;
    public static int[]? ShotTickOverride;
    static int[] ShotTicks => ShotTickOverride ?? DemoScript.ShotTicks;

    public LookGame(string? shotPrefix = null, bool debugPasses = false)
    {
        _shotPrefix = shotPrefix; _debugPasses = debugPasses;
        // Screenshots keep the old 1024-wide window (reference images). A live desktop window gets the phone's shape (2340 x 1080
        // = 390 internal px wide at height 176), so it shows the same amount of room as the phone and not a narrower, more zoomed view.
        int winH = TargetH * Math.Max(1, (int)MathF.Round(704f / TargetH));
        int winW = shotPrefix != null ? 1024 : (int)(390f * TargetH / 176f) * (winH / TargetH);
        _gdm = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = WindowSize?.X ?? winW, PreferredBackBufferHeight = WindowSize?.Y ?? winH };
        IsMouseVisible = true; // desktop: draw the pointer (Android ignores it)
        IsFixedTimeStep = shotPrefix == null;
        Content.RootDirectory = "Content";
    }

    protected override void LoadContent()
    {
        _sb = new SpriteBatch(GraphicsDevice);
        _spriteFx = Content.Load<Effect>("Sprite");
        _litFx = Content.Load<Effect>("Lit");
        _sheets = new Sheets(Content);
        _ppu = _sheets.Ppu; _k = _ppu / 40f;
        _world = NewWorld();
        _anim = new Anim(_sheets);
        if (TuneMode) IsFixedTimeStep = true;

        _tiles = new Texture2D(GraphicsDevice, _world.Map.Width, _world.Map.Depth);
        var td = new Color[_world.Map.Width * _world.Map.Depth];
        for (int z = 0; z < _world.Map.Depth; z++)
            for (int x = 0; x < _world.Map.Width; x++)
                td[z * _world.Map.Width + x] = new Color((byte)Math.Min(255, _world.Map.HeightAt(x, z) / 4f * 255f + 0.5f), 0, 0);
        _tiles.SetData(td);

        _fireball = Glow.Blob(GraphicsDevice, FbSize, new[] { new Color(255, 250, 210, 255), new Color(255, 205, 80, 255), new Color(255, 125, 25, 255), new Color(190, 45, 10, 255) });
        _fireballTrail = Glow.Blob(GraphicsDevice, Math.Max(3, FbSize * 3 / 4) | 1, new[] { new Color(255, 190, 70, 255), new Color(230, 100, 25, 255), new Color(140, 40, 10, 255) });
        _flash = Glow.Blob(GraphicsDevice, 33, new[] { new Color(255, 255, 235, 255), new Color(255, 230, 140, 220), new Color(255, 170, 60, 140) });
        _burst = Glow.Blob(GraphicsDevice, BurstSize, new[] { new Color(255, 230, 150, 200), new Color(255, 160, 50, 120), new Color(200, 80, 20, 70) });
        _flame = Glow.Flame(GraphicsDevice, _k);
        _pixel = new Texture2D(GraphicsDevice, 1, 1); _pixel.SetData(new[] { Color.White });
        CreateTargets();
        InitPlay();
        if (TuneSet == "file" && TuneValues == null) { TuneValues = TuneLogPath; TuneSet = null; }
        if (TuneValues != null && File.Exists(TuneValues))
        {
            var last = File.ReadAllLines(TuneValues).LastOrDefault(l => l.Trim().Length > 0 && !l.TrimStart().StartsWith("#"));
            if (last != null) foreach (var kv in last.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)) { var q = kv.Split('='); if (q.Length == 2) foreach (var a in _t.All) if (a.Name == q[0]) a.Value = float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); }
        }
        if (TuneSet != null) foreach (var kv in TuneSet.Split(',')) { var q = kv.Split('='); foreach (var a in _t.All) if (a.Name == q[0]) a.Value = float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); }
        if (TuneMode && TuneStartTick > 0) SetTick(TuneStartTick);
    }

    int FbSize => Math.Max(5, (int)MathF.Round(28 * _k)) | 1; // about 10 px at 22 px characters
    int BurstSize => Math.Max(9, (int)MathF.Round(25 * _k * 1.4f)) | 1;

    void CreateTargets()
    {
        int bw = GraphicsDevice.PresentationParameters.BackBufferWidth, bh = GraphicsDevice.PresentationParameters.BackBufferHeight;
        _scale = Math.Max(1, bh / TargetH);
        _w = Math.Max(64, bw / _scale);
        _colour?.Dispose(); _normal?.Dispose(); _height?.Dispose(); _lit?.Dispose();
        _colour = new RenderTarget2D(GraphicsDevice, RtW, RtH, false, SurfaceFormat.Color, DepthFormat.None);
        _normal = new RenderTarget2D(GraphicsDevice, RtW, RtH, false, SurfaceFormat.Color, DepthFormat.None);
        _height = new RenderTarget2D(GraphicsDevice, RtW, RtH, false, SurfaceFormat.Color, DepthFormat.None);
        _lit = new RenderTarget2D(GraphicsDevice, RtW, RtH, false, SurfaceFormat.Color, DepthFormat.None);
    }

    // ---------------- simulation ----------------

    void StepWorld()
    {
        if (UseDemoScript) { foreach (var c in DemoScript.CommandsAt(_world.TickCount)) _world.Submit(c); }
        else PlayTick();
        _prevPos.Clear();
        _ticksSince++;
        foreach (var e in _world.Entities) _prevPos[e.Id] = e.Pos;
        _world.Tick();
        foreach (var e in _world.DrainEvents())
        {
            _anim.OnEvent(e, _world);
            if (Playing) PlayEvent(e);
            if (_shotPrefix != null) Console.WriteLine($"EVENT t={e.Tick} {e.Kind} e={e.EntityId} amount={e.Amount} pos=({e.Pos.X:F1},{e.Pos.Y:F1},{e.Pos.Z:F1})");
            if (e.Kind is EventKind.FireballLanded or EventKind.FireballHitWall)
                _impacts.Add(new Impact(new Vector3(e.Pos.X, e.Pos.Y, e.Pos.Z), e.Tick, e.Kind == EventKind.FireballHitWall));
        }
        _impacts.RemoveAll(im => _world.TickCount - im.Tick > 10);
    }

    protected override void Update(GameTime gameTime)
    {
        if (TuneMode) { UpdateTune(gameTime); base.Update(gameTime); return; }
        if (_shotPrefix != null)
        {
            if (JitterTrace != null)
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
            if (LogCommands && _frames++ % 60 == 0) Console.WriteLine($"ACTIVE {IsActive} touches {TouchPanel.GetState().Count} mouse {Mouse.GetState().LeftButton}");
            if (!IsActive) { if (Playing) CancelPointer(); _alpha = (float)(_acc / GameConfig.TickSeconds); base.Update(gameTime); return; }
            // R restarts the demo from tick 0 (live demo only): a fresh World from the same setup.
            _kbPrev = _kb; _kb = Keyboard.GetState();
            if (Pressed(Keys.R)) RestartPlay();
            if (Playing && !StressMode) PollPointer();
            _acc += gameTime.ElapsedGameTime.TotalSeconds;
            long tk0 = System.Diagnostics.Stopwatch.GetTimestamp();
            while (_acc >= GameConfig.TickSeconds) { StepWorld(); _acc -= GameConfig.TickSeconds; }
            _tickMsAcc += (System.Diagnostics.Stopwatch.GetTimestamp() - tk0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            _alpha = (float)(_acc / GameConfig.TickSeconds);
        }
        base.Update(gameTime);
    }

    // ---------------- live tuning ----------------

    void SetTick(int n)
    {
        _world = DemoScript.CreateWorld(); _anim = new Anim(_sheets); _impacts.Clear(); _prevPos.Clear();
        while (_world.TickCount < n) StepWorld();
        _tuneTick = n;
    }

    bool Pressed(Keys k) => _kb.IsKeyDown(k) && _kbPrev.IsKeyUp(k);

    void UpdateTune(GameTime gt)
    {
        _alpha = 0;
        _kbPrev = _kb; _kb = Keyboard.GetState();
        if (!IsActive) return;
        bool shift = _kb.IsKeyDown(Keys.LeftShift) || _kb.IsKeyDown(Keys.RightShift), ctrl = _kb.IsKeyDown(Keys.LeftControl) || _kb.IsKeyDown(Keys.RightControl);
        if (Pressed(Keys.Escape)) { Exit(); return; }
        if (Pressed(Keys.Up)) _sel = (_sel + _t.All.Count - 1) % _t.All.Count;
        if (Pressed(Keys.Down)) _sel = (_sel + 1) % _t.All.Count;
        var p = _t.All[_sel];
        int dir = (_kb.IsKeyDown(Keys.Right) ? 1 : 0) - (_kb.IsKeyDown(Keys.Left) ? 1 : 0);
        bool fresh = Pressed(Keys.Right) || Pressed(Keys.Left);
        if (dir == 0) _repeat = 0;
        else
        {
            if (fresh) _repeat = -0.35; // wait before auto-repeat
            else _repeat += gt.ElapsedGameTime.TotalSeconds;
            if (fresh || _repeat >= 0.06)
            {
                if (!fresh) _repeat = 0;
                float mul = shift ? 0.1f : ctrl ? 10f : 1f;
                p.Value = Math.Clamp(MathF.Round((p.Value + dir * p.Step * mul) * 10000f) / 10000f, p.Min, p.Max);
            }
        }
        if (Pressed(Keys.R)) { if (shift) foreach (var a in _t.All) a.Value = a.Default; else p.Value = p.Default; }
        if (Pressed(Keys.P))
        {
            string line = _t.Line();
            Console.WriteLine("TUNE " + line);
            Directory.CreateDirectory(Path.GetDirectoryName(TuneLogPath)!);
            File.AppendAllText(TuneLogPath, $"# {DateTime.Now:s} tick={_tuneTick}\n{line}\n");
        }
        if (Pressed(Keys.S)) _wantShot = true;
        if (Pressed(Keys.L)) _t.All.First(x => x.Name == "torches_on").Value = _t["torches_on"] < 0.5f ? 1f : 0f;
        if (Pressed(Keys.F) && _tuneTick != 6) SetTick(6);
        if (Pressed(Keys.T) && _tuneTick != 0) SetTick(0);
    }

    void DrawTuneOverlay(int bw, int bh)
    {
        const int sc = 2, rowH = (PixelFont.H + 1) * sc;
        int n = _t.All.Count;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _sb.Draw(_pixel, new Rectangle(0, 0, 34 * PixelFont.W * sc + 8, n * rowH + 2 * rowH + 8), new Color(0, 0, 0, 170));
        PixelFont.Draw(_sb, _pixel, $"TICK {_tuneTick}  UP/DN SEL  L/R CHANGE  SHIFT FINE CTRL COARSE", 4, 4, 1, Color.White);
        PixelFont.Draw(_sb, _pixel, "R RESET  SHIFT+R ALL  P PRINT  S SHOT  F/T TICK 6/0  ESC", 4, 4 + 9, 1, Color.White);
        for (int i = 0; i < n; i++)
        {
            var a = _t.All[i];
            int y = 4 + 2 * 9 + i * rowH;
            bool sel = i == _sel;
            if (sel) _sb.Draw(_pixel, new Rectangle(2, y - 2, 34 * PixelFont.W * sc + 4, rowH), new Color(200, 140, 20, 220));
            string val = a.Value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            string mark = Math.Abs(a.Value - a.Default) > 1e-5f ? "*" : " ";
            PixelFont.Draw(_sb, _pixel, (sel ? ">" : " ") + a.Name.PadRight(17) + val.PadLeft(7) + mark, 4, y, sc, sel ? Color.White : new Color(230, 230, 200));
        }
        _sb.End();
    }

    // ---------------- projection ----------------

    static Vector3 ToScene(float wx, float y, float wz) => new((wx - wz) * Inv2, y, (wx + wz) * Inv2);

    Vector2 Proj(float wx, float y, float wz)
    {
        var s = ToScene(wx, y, wz);
        return new Vector2(_ox + s.X * _ppu, _oy - (s.Y * Cos30 - s.Z * Sin30) * _ppu);
    }

    Point ProjI(float wx, float y, float wz)
    {
        var p = Proj(wx, y, wz);
        return new Point((int)MathF.Round(p.X), (int)MathF.Round(p.Y));
    }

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
            if (FocusOverride is { } fo) { fx = fo.X; fz = fo.Y; }
        }
        else
        {
            // locked on the interpolated hero position (no smoothing: the entities already move smoothly, and an eased camera only
            // lags behind him and creeps after he stops). Leaning towards a banshee uses a weight that eases only when she appears or dies.
            var h = RenderPos(_world.Hero);
            fx = h.X; fz = h.Z;
            bool alive = false; Entity? banshee = null;
            foreach (var e in _world.Entities) if (e.Kind == EntityKind.Banshee) { banshee = e; alive = e.IsAlive; break; }
            _leanW = CameraFollow.LeanWeight(_leanW, alive, _frameDt, _camInit && CamTau <= 0 ? LeanSeconds : 0f);
            if (banshee != null && _leanW > 0f)
            {
                var q = RenderPos(banshee);
                fx += (q.X - h.X) * EnemyBias * _leanW; fz += (q.Z - h.Z) * EnemyBias * _leanW;
            }
            if (FocusOverride is { } fo) { fx = fo.X; fz = fo.Y; }
            if (CamTau > 0) // trial aid (--cam-tau): the old eased camera, to compare
            {
                if (!_camInit) { _camX = fx; _camZ = fz; }
                else { _camX = CameraFollow.Ease(_camX, fx, _frameDt, CamTau); _camZ = CameraFollow.Ease(_camZ, fz, _frameDt, CamTau); }
                fx = _camX; fz = _camZ;
            }
            _camInit = true;
        }
        var f = ToScene(fx, 0, fz);
        float oxf = _w / 2f - f.X * _ppu + Margin, oyf = TargetH * 0.64f - f.Z * Sin30 * _ppu + Margin;
        _oxf = oxf; _oyf = oyf;
        _ox = MathF.Round(oxf); _oy = MathF.Round(oyf);
        _shiftX = _shiftY = 0;
        if (Smooth && !NoSubpixel && _scale > 0)
        {
            _shiftX = (int)MathF.Round((oxf - _ox) * _scale);
            _shiftY = (int)MathF.Round((oyf - _oy) * _scale);
        }
        _effOx = _ox + _shiftX / (float)Math.Max(1, _scale); _effOy = _oy + _shiftY / (float)Math.Max(1, _scale);
    }

    // ---------------- draw list ----------------

    struct Item
    {
        public Sheet Sheet; public Rectangle Src; public Point TopLeft; public float Key; public bool IsWall; public int Seq;
        public float Lift; public bool Fade, IsChar, IsBanshee; public Vector2 FadeCentre; public float FadeRadius;
        public Rectangle Rect => new(TopLeft.X, TopLeft.Y, Src.Width, Src.Height);
    }

    readonly List<Item> _floor = new(), _items = new();

    Item MakeItem(Sheet s, Rectangle src, Vec3 ground, float key, bool wall)
    {
        var p = ProjI(ground.X, ground.Y, ground.Z);
        return new Item { Sheet = s, Src = src, TopLeft = new Point(p.X - s.AnchorX, p.Y - s.AnchorY), Key = key, IsWall = wall, Seq = _items.Count };
    }

    bool Visible(Rectangle r) => r.Right > 0 && r.Bottom > 0 && r.X < RtW && r.Y < RtH;

    void BuildScene(float tickF)
    {
        _floor.Clear(); _items.Clear();
        var map = _world.Map;
        for (int z = 0; z < map.Depth; z++)
            for (int x = 0; x < map.Width; x++)
            {
                float h = map.HeightAt(x, z);
                if (h <= 0)
                {
                    int variant = (x * 7 + z * 13 + (x * z)) % _sheets.FloorVariants;
                    var it = MakeItem(_sheets.Floor, new Rectangle(variant * _sheets.Floor.FrameW, 0, _sheets.Floor.FrameW, _sheets.Floor.FrameH), new Vec3(x + 0.5f, 0, z + 0.5f), 0, false);
                    if (Visible(it.Rect)) _floor.Add(it);
                }
                else
                {
                    var sh = _sheets.WallFor(h);
                    var it = MakeItem(sh, new Rectangle(0, 0, sh.FrameW, sh.FrameH), new Vec3(x + 0.5f, 0, z + 0.5f), x + z + 1f, true);
                    if (Visible(it.Rect)) _items.Add(it);
                }
            }

        foreach (var t in ActiveTorches)
        {
            // the torch hangs on the room-side face of its wall tile
            float gx = t.TileX + 0.5f + t.FaceDir.X * 0.5f, gz = t.TileZ + 0.5f + t.FaceDir.Y * 0.5f;
            int dir = (Anim.DirIndex(t.FaceDir.X, t.FaceDir.Y) + TorchDirOffset) & 7;
            var it = MakeItem(_sheets.Torch, new Rectangle(0, dir * _sheets.Torch.FrameH, _sheets.Torch.FrameW, _sheets.Torch.FrameH), new Vec3(gx, 0, gz), gx + gz + 0.6f, false);
            if (Visible(it.Rect)) _items.Add(it);
        }

        foreach (var e in _world.Entities)
        {
            if (e.Kind == EntityKind.Chest)
            {
                var sh = e.Opened ? _sheets.ChestOpen : _sheets.ChestClosed;
                _items.Add(MakeItem(sh, new Rectangle(0, 0, sh.FrameW, sh.FrameH), e.Pos, e.Pos.X + e.Pos.Z + 0.3f, false));
            }
            else
            {
                var (sh, src) = _anim.Frame(e, _world, tickF);
                var rp = RenderPos(e);
                var ci = MakeItem(sh, src, rp, rp.X + rp.Z + 0.3f, false); // feet at the entity's height (the banshee floats)
                ci.IsChar = true; ci.IsBanshee = e.Kind == EntityKind.Banshee; ci.Lift = e.Pos.Y;
                _items.Add(ci);
            }
        }
        _items.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Seq.CompareTo(b.Seq));

        // walls in front of the hero that overlap him fade out
        var hero = _world.Hero;
        var hrp = RenderPos(hero);
        var hp = ProjI(hrp.X, 0, hrp.Z);
        var heroRect = new Rectangle(hp.X - (int)(0.45f * _ppu), hp.Y - (int)(1.8f * _ppu * Cos30) - 2, (int)(0.9f * _ppu) + 1, (int)(1.8f * _ppu * Cos30) + 3);
        float heroKey = hrp.X + hrp.Z + 0.3f;
        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            if (it.IsWall && it.Key > heroKey && it.Rect.Intersects(heroRect))
            {
                it.Fade = true; it.FadeCentre = new Vector2(hp.X, hp.Y - 0.9f * _ppu * Cos30); it.FadeRadius = 0.85f * _ppu * Cos30 + 3;
                _items[i] = it;
            }
        }
    }

    // ---------------- passes ----------------

    void DrawPass(RenderTarget2D rt, string technique, int pass)
    {
        GraphicsDevice.SetRenderTarget(rt);
        GraphicsDevice.Clear(pass == 1 ? new Color(128, 128, 255) : Color.Black);
        _spriteFx.CurrentTechnique = _spriteFx.Techniques[technique];
        _spriteFx.Parameters["FadeOn"]?.SetValue(0f);
        Begin();
        foreach (var it in _floor) Draw(it, pass);
        foreach (var it in _items)
        {
            if (it.Fade)
            {
                _sb.End();
                _spriteFx.Parameters["FadeOn"]?.SetValue(1f);
                _spriteFx.Parameters["SpriteOrigin"]?.SetValue(new Vector2(it.TopLeft.X, it.TopLeft.Y));
                _spriteFx.Parameters["TexSize"]?.SetValue(new Vector2(it.Src.Width, it.Src.Height));
                _spriteFx.Parameters["FadeCentre"]?.SetValue(it.FadeCentre);
                _spriteFx.Parameters["FadeRadius"]?.SetValue(it.FadeRadius);
                Begin(); Draw(it, pass); _sb.End();
                _spriteFx.Parameters["FadeOn"]?.SetValue(0f);
                Begin();
            }
            else Draw(it, pass);
        }
        _sb.End();
    }

    void Begin() => _sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, RasterizerState.CullNone, _spriteFx);

    void Draw(Item it, int pass)
    {
        var tex = pass == 0 ? it.Sheet.Colour : pass == 1 ? it.Sheet.Normal : it.Sheet.Height;
        var tint = Color.White;
        if (pass == 1 && it.IsChar) tint = new Color((byte)255, (byte)255, (byte)255, (byte)(it.IsBanshee ? 102 : 128)); // character mark: alpha 0.5 hero, 0.4 banshee
        if (pass == 2) { byte v = (byte)Math.Clamp((int)MathF.Round(it.Sheet.Scale / 4f * 255f), 0, 255); byte lift = (byte)Math.Clamp((int)MathF.Round(it.Lift / 4f * 255f), 0, 255); tint = new Color(v, lift, (byte)0, (byte)255); }
        _sb.Draw(tex, new Vector2(it.TopLeft.X, it.TopLeft.Y), it.Src, tint);
    }

    static readonly VertexPositionColorTexture[] Quad =
    {
        new(new Vector3(-1, 1, 0), Color.White, new Vector2(0, 0)),
        new(new Vector3(1, 1, 0), Color.White, new Vector2(1, 0)),
        new(new Vector3(-1, -1, 0), Color.White, new Vector2(0, 1)),
        new(new Vector3(1, -1, 0), Color.White, new Vector2(1, 1)),
    };

    void LightPass(float tickF)
    {
        var pos = new List<Vector3>(); var col = new List<Vector3>();
        float flick = 1f + 0.06f * MathF.Sin(tickF * 0.9f) + 0.04f * MathF.Sin(tickF * 2.3f + 1f);
        if (NoFlicker) flick = 1f;
        float torchFlick = Smooth ? 1f : flick; // smooth modes: the flicker is applied after quantisation, in the shader
        int torchCount = 0;
        if (StressMode) AddStressLights(pos, col, tickF);
        foreach (var t in ActiveTorches)
        {
            if (_t["torches_on"] < 0.5f) break;
            float lx = t.TileX + 0.5f + t.FaceDir.X * (0.5f + 0.35f), lz = t.TileZ + 0.5f + t.FaceDir.Y * (0.5f + 0.35f);
            pos.Add(ToScene(lx, 1.9f, lz)); col.Add(TorchCol * torchFlick * _t["torch_mul"]); torchCount++;
        }
        var fireCol = FireCol;
        foreach (var f in _world.Fireballs) { var p = f.Position; pos.Add(ToScene(p.X, p.Y, p.Z)); col.Add(fireCol); }
        var hero = _world.Hero.Pos;
        foreach (var im in _impacts)
        {
            float age = _world.TickCount + _alpha - im.Tick;
            if (age < 0 || age > 8) continue;
            var m = im.Map;
            if (im.Wall)
            {
                float dx = hero.X - m.X, dz = hero.Z - m.Z, l = MathF.Sqrt(dx * dx + dz * dz);
                if (l > 0.01f) { m.X += dx / l * 0.45f; m.Z += dz / l * 0.45f; }
            }
            pos.Add(ToScene(m.X, Math.Max(0.6f, m.Y), m.Z)); col.Add(fireCol * (1f - age / 8f));
        }
        int lightCount = Math.Min(8, pos.Count);
        var posA = new Vector3[8]; var colA = new Vector3[8];
        for (int i = 0; i < lightCount; i++) { posA[i] = pos[i]; colA[i] = col[i]; }

        var cands = new List<CasterCandidate>();
        foreach (var e in _world.Entities)
        {
            if (!e.IsAlive) continue;
            var rp = RenderPos(e); var sp = Proj(rp.X, rp.Y, rp.Z);
            cands.Add(new CasterCandidate(e.Id, e.Kind, rp.X, rp.Y, rp.Z, sp.X, sp.Y));
        }
        var casters = ShadowCasters.Select(cands, _world.Hero.Id, RtW, RtH, 3f * _ppu); // a shadow reaches about 3 tiles
        var charA = new Vector3[ShadowCasters.Max]; var radA = new Vector3[ShadowCasters.Max];
        int cc = casters.Count;
        for (int i = 0; i < cc; i++) { charA[i] = ToScene(casters[i].X, casters[i].Y, casters[i].Z); var rr = casters[i].Radius; radA[i] = new Vector3(rr.X, rr.Y, rr.Z); }
        _shadowCasterCount = cc;

        var p_ = _litFx.Parameters;
        p_["Ppu"].SetValue(_ppu);
        p_["Res"].SetValue(new Vector2(RtW, RtH));
        p_["Origin"].SetValue(new Vector2(_ox, _oy));
        p_["MapSize"].SetValue(new Vector2(_world.Map.Width, _world.Map.Depth));
        p_["LightPos"].SetValue(posA); p_["LightCol"].SetValue(colA); p_["LightCount"].SetValue((float)lightCount);
        p_["CharPos"].SetValue(charA); p_["CharCount"].SetValue((float)cc);
        p_["CharRadius"].SetValue(radA);
        p_["Steps"].SetValue(16f);
        p_["TorchCount"]?.SetValue((float)torchCount);
        p_["Flicker"]?.SetValue(Smooth ? flick : 1f);
        p_["Ambient"].SetValue(new Vector3(_t["amb_r"], _t["amb_g"], _t["amb_b"]));
        p_["Atten"].SetValue(_t["atten"]);
        p_["Levels"].SetValue(MathF.Round(_t["levels"]));
        _t.Apply(_litFx);
        p_["Debug"].SetValue(0f);
        p_["CharSaturation"]?.SetValue(1.0f); p_["CharContrast"]?.SetValue(1.0f); // the exporter already grades characters
        p_["Saturation"]?.SetValue(0.6f);
        p_["ColourTex"].SetValue(_colour); p_["NormalTex"].SetValue(_normal);
        p_["HeightTex"].SetValue(_height); p_["TileTex"].SetValue(_tiles);

        GraphicsDevice.SetRenderTarget(_lit);
        GraphicsDevice.Clear(Color.Black);
        for (int i = 0; i < 4; i++) GraphicsDevice.SamplerStates[i] = SamplerState.PointClamp;
        GraphicsDevice.BlendState = StressMode && StressLoad > 1 && LoadAdditive ? BlendState.Additive : BlendState.Opaque;
        for (int pass = 0; pass < Math.Max(1, StressMode ? StressLoad : 1); pass++) // extra passes redraw the same picture: spare-capacity probe
        {
            _litFx.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, Quad, 0, 2);
        }
    }

    void Overlays(float tickF)
    {
        _sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp);
        // torch flames
        int n = 0;
        foreach (var t in ActiveTorches)
        {
            if (_t["torches_on"] < 0.5f) break;
            float gx = t.TileX + 0.5f + t.FaceDir.X * 0.5f, gz = t.TileZ + 0.5f + t.FaceDir.Y * 0.5f;
            var p = ProjI(gx, 1.85f, gz);
            int sway = (int)MathF.Round(MathF.Sin(tickF * 0.7f + n * 2f));
            int stretch = (((int)(tickF * 0.5f) + n) % 3 == 0) ? 1 : 0;
            _sb.Draw(_flame, new Rectangle(p.X - _flame.Width / 2 + sway, p.Y - _flame.Height - stretch, _flame.Width, _flame.Height + stretch), Color.White);
            n++;
        }
        // fireballs: a short ember trail (positions of the last 6 ticks), then the glowing ball with a flicker
        foreach (var f in _world.Fireballs)
        {
            for (int j = 6; j >= 1; j--)
            {
                float age = Math.Max(0, f.Age + _alpha - j);
                var tp = PosAt(f, age);
                var q = ProjI(tp.X, tp.Y, tp.Z);
                int sz = Math.Max(3, (int)MathF.Round(_fireballTrail.Width * (1.15f - j * 0.13f))) | 1;
                float fade = 0.85f * (1f - (j - 1) / 6f);
                _sb.Draw(_fireballTrail, new Rectangle(q.X - sz / 2, q.Y - sz / 2, sz, sz), Color.White * fade);
            }
            var fp = PosAt(f, f.Age + _alpha);
            var c = ProjI(fp.X, fp.Y, fp.Z);
            float flick = 1f + 0.08f * MathF.Sin(tickF * 2.1f) + 0.06f * MathF.Sin(tickF * 5.3f + 1f);
            int fs = (int)MathF.Round(_fireball.Width * flick);
            _sb.Draw(_fireball, new Rectangle(c.X - fs / 2, c.Y - fs / 2, fs, fs), Color.White);
        }
        // impact burst and a short bright flash
        foreach (var im in _impacts)
        {
            float age = _world.TickCount + _alpha - im.Tick;
            if (age < 0 || age > 6) continue;
            var c = ProjI(im.Map.X, im.Map.Y, im.Map.Z);
            int sz = (int)((10 + age * 4) * _k * 1.4f) + 4;
            _sb.Draw(_burst, new Rectangle(c.X - sz / 2, c.Y - sz / 2, sz, sz), Color.White * (1f - age / 6f));
            if (age < 2.5f)
            {
                int fl = (int)((20 + age * 14) * _k * 1.4f) + 5;
                _sb.Draw(_flash, new Rectangle(c.X - fl / 2, c.Y - fl / 2, fl, fl), Color.White * (1f - age / 2.5f));
            }
        }
        _sb.End();
    }

    static Vec3 PosAt(Fireball f, float age)
    {
        float s = f.Duration <= 0 ? f.Result.S : f.Result.S * Math.Min(1f, age / f.Duration);
        return new Vec3(f.Start.X + (f.Target.X - f.Start.X) * s, FireballTrace.HeightAt(f.Start, f.Target, f.Apex, s), f.Start.Z + (f.Target.Z - f.Start.Z) * s);
    }

    static readonly RasterizerState ScissorRaster = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    void Present(RenderTarget2D? target, int bw, int bh)
    {
        GraphicsDevice.SetRenderTarget(target);
        GraphicsDevice.Clear(Color.Black);
        int sc = Math.Max(1, Math.Min(bw / _w, bh / TargetH));
        var vis = new Rectangle((bw - _w * sc) / 2, (bh - TargetH * sc) / 2, _w * sc, TargetH * sc);
        int m = Margin;
        // the whole target (with its margin) is drawn, shifted by the sub-pixel remainder; the margin is cut off at the visible rectangle
        var dest = new Rectangle(vis.X + _shiftX - m * sc, vis.Y + _shiftY - m * sc, RtW * sc, RtH * sc);
        if (m > 0) GraphicsDevice.ScissorRectangle = vis;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, m > 0 ? ScissorRaster : RasterizerState.CullCounterClockwise);
        _sb.Draw(_lit, dest, Color.White);
        _sb.End();
    }

    protected override void Draw(GameTime gameTime)
    {
        var pp = GraphicsDevice.PresentationParameters;
        if (pp.BackBufferHeight / TargetH != _scale || pp.BackBufferWidth / _scale != _w) CreateTargets();
        _drawn = true;
        long drawStart = System.Diagnostics.Stopwatch.GetTimestamp();
        _frameDt = JitterTrace != null ? 1f / 60f : Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, 1f / 240f, 0.1f);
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
        if (Playing) DrawHud(pp.BackBufferWidth, pp.BackBufferHeight);
        if (ShowFps && _fpsText.Length > 0) DrawFps(pp.BackBufferWidth);
        if (_stats != null || StressMode) _lastDrawMs = (System.Diagnostics.Stopwatch.GetTimestamp() - drawStart) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (TuneMode)
        {
            _frames++;
            bool auto = TuneAutoShot != null && _frames == 3;
            if (_wantShot || auto)
            {
                _wantShot = false;
                int sw = _w * _scale, sh = TargetH * _scale;
                using (var rt = new RenderTarget2D(GraphicsDevice, sw, sh, false, SurfaceFormat.Color, DepthFormat.None))
                {
                    Present(rt, sw, sh);
                    string path = TuneAutoShot ?? "";
                    if (!auto) { do { path = $"screenshots/m3p/tune-{++_tuneShots}.png"; } while (File.Exists(path)); }
                    Save(rt, path);
                    if (auto) { GraphicsDevice.SetRenderTarget(rt); DrawTuneOverlay(sw, sh); Save(rt, path.Replace(".png", "-overlay.png")); } // trial aid: the overlay as drawn
                }
                GraphicsDevice.SetRenderTarget(null);
                if (auto) Exit();
            }
            DrawTuneOverlay(pp.BackBufferWidth, pp.BackBufferHeight);
            base.Draw(gameTime);
            return;
        }

        if (JitterTrace != null) { Trace(gameTime); return; }
        if (_shotPrefix != null && _shotIndex < ShotTicks.Length && ShotClock == ShotTicks[_shotIndex])
        {
            int sw = _w * _scale, sh = TargetH * _scale;
            using (var rt = new RenderTarget2D(GraphicsDevice, sw, sh, false, SurfaceFormat.Color, DepthFormat.None))
            {
                Present(rt, sw, sh);
                if (Playing) DrawHud(sw, sh);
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

    double _lastDrawMs, _prevDrawMs; float _prevEffOx, _prevEffOy; bool _haveEff;
    static readonly (float X, float Z)[] TorchPts = Torches.Select(t => (t.TileX + 0.5f, t.TileZ + 0.5f)).ToArray();

    /// <summary>Frame statistics (intent extra log / DC_LOG=1, and the fps overlay): once per second one FRAMES line.</summary>
    void RecordFrame(long drawStart)
    {
        if (_shotPrefix != null || TuneMode) return;
        if (StressMode) RecordStress(drawStart);
        if (CamLog)
        {
            var hr = RenderPos(_world.Hero); var hpi = ProjI(hr.X, 0, hr.Z);
            Console.WriteLine($"CAM {PhysX(_ox)} {PhysY(_oy)} {PhysX(hpi.X)} {PhysY(hpi.Y)} lag {HeroLag().X * _scale:F1} {HeroLag().Y * _scale:F1} t {System.Diagnostics.Stopwatch.GetTimestamp() * 1000 / System.Diagnostics.Stopwatch.Frequency}");
        }
        if (!(LogCommands || ShowFps)) return;
        _stats ??= new FrameStats();
        long now = drawStart;
        if (_lastStamp != 0)
        {
            double ms = (now - _lastStamp) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            float cd = _haveEff ? MathF.Max(MathF.Abs(_effOx - _prevEffOx), MathF.Abs(_effOy - _prevEffOy)) : 0f;
            _stats.Add(ms, _ticksSince, cd, _prevDrawMs);
            if (_stats.Due)
            {
                var h = _world.Hero.Pos;
                float nd = FrameStats.NearestDistance(h.X, h.Z, TorchPts);
                string extra = string.Format(System.Globalization.CultureInfo.InvariantCulture, "hero ({0:F1},{1:F1}) torchDist {2:F1} fireball {3} shift {4},{5}", h.X, h.Z, nd, _world.Fireballs.Count > 0 ? 1 : 0, _shiftX, _shiftY);
                _fpsText = FrameStats.Overlay(_stats.AvgMs, _stats.WorstMs);
                if (LogCommands) Console.WriteLine(_stats.TakeLine(extra)); else _stats.TakeLine(extra);
            }
        }
        _lastStamp = now; _ticksSince = 0; _prevEffOx = _effOx; _prevEffOy = _effOy; _haveEff = true; _prevDrawMs = _lastDrawMs;
    }

    // ---- stress run ----
    readonly RunSummary _run = new();
    long _stressStart, _stressLast; bool _stressDone;
    double _tickMsAcc, _sceneMs;
    string _stressInfo => $"lights={Stress!.Value.Lights} enemies={Stress!.Value.Enemies} height={InternalHeight} load={StressLoad} scale={_scale} shadowCasters={_shadowCasterCount}/{_world.Entities.Count(e => e.IsAlive)} warmup={StressWarmup.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

    /// <summary>Per frame: after the warm-up, collect frame interval, Draw CPU, tick CPU and scene-build CPU; after StressSeconds print the STRESS_SUMMARY line once.</summary>
    void RecordStress(long now)
    {
        double toMs = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (_stressStart == 0) { _stressStart = now; Console.WriteLine("STRESS_START " + _stressInfo); }
        else if (!_stressDone)
        {
            double sinceStart = (now - _stressStart) * toMs / 1000.0;
            if (sinceStart >= StressWarmup)
            {
                _run.Add((now - _stressLast) * toMs, _prevDrawMs, _tickMsAcc, _sceneMs);
                if (sinceStart >= StressWarmup + StressSeconds)
                {
                    _stressDone = true;
                    var r = _run.Compute();
                    Console.WriteLine(r.Line(_stressInfo));
                    _fpsText = string.Format(System.Globalization.CultureInfo.InvariantCulture, "DONE AVG {0:F1} WORST {1:F1}", r.AvgMs, r.WorstMs);
                }
            }
        }
        _stressLast = now; _tickMsAcc = 0;
    }

    World NewWorld() => Stress is { } sp ? StressWorld.Create(sp) : DemoScript.CreateWorld();
    readonly StressBot _bot = new();

    void AddStressLights(List<Vector3> pos, List<Vector3> col, float tickF)
    {
        var hero = RenderPos(_world.Hero);
        float t = tickF * GameConfig.TickSeconds;
        for (int i = 0; i < Stress!.Value.Lights; i++)
        {
            var (x, y, z) = StressLights.Position(i, Stress!.Value.Lights, hero.X, hero.Z, t);
            var (r, g, b) = StressLights.Colour(i);
            pos.Add(ToScene(x, y, z)); col.Add(new Vector3(r, g, b));
        }
    }

    void DrawFps(int bw)
    {
        int sc = Math.Max(2, (int)MathF.Round(Density));
        int tw = _fpsText.Length * (PixelFont.W + 1) * sc;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        int x = (bw - tw) / 2, y = SafeTop + 2;
        _sb.Draw(_pixel, new Rectangle(x - sc, y - sc, tw + 2 * sc, (PixelFont.H + 2) * sc), new Color(0, 0, 0, 150));
        PixelFont.Draw(_sb, _pixel, _fpsText, x, y, sc, Color.White);
        _sb.End();
    }

    // Trial aid: per display frame, the camera origin, the hero's screen position, the measured scroll of the far wall
    // (best whole-pixel shift of the top rows of the colour target against the previous frame) and the torch-pool pixels.
    void Trace(GameTime gameTime)
    {
        if (_traceOut == null)
        {
            _traceOut = new System.IO.StreamWriter(JitterTrace!);
            _traceOut.WriteLine("frame,tick,alpha,ox,oy,hero_x,hero_y,scroll_dx,scroll_dy,torch_edge_moved_px,origin_phys_x,origin_phys_y,hero_phys_x,hero_phys_y,lag_x_internal,lag_y_internal");
        }
        int tick = _world.TickCount;
        const int rows = 36;
        var strip = new Color[_w * rows];
        _colour.GetData(0, new Rectangle(0, 0, _w, rows), strip, 0, strip.Length);
        int bdx = 0, bdy = 0;
        if (_prevStrip != null)
        {
            long best = long.MaxValue;
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    long err = 0;
                    for (int y = 6; y < rows - 6; y++)
                        for (int x = 6; x < _w - 6; x++)
                            if (strip[y * _w + x] != _prevStrip[(y - dy) * _w + (x - dx)]) err++;
                    if (err < best) { best = err; bdx = dx; bdy = dy; }
                }
        }
        _prevStrip = strip;
        // torch-pool pixels: a window on the lit target around the first torch flame, compared with the previous frame
        var tp = ProjI(Torches[0].TileX + 0.5f, 1.85f, Torches[0].TileZ + 1f);
        var win = Rectangle.Intersect(new Rectangle(tp.X - 36, tp.Y - 24, 72, 48), new Rectangle(0, 0, _w, TargetH));
        var lit = new Color[win.Width * win.Height];
        _lit.GetData(0, win, lit, 0, lit.Length);
        // band edges: pixels whose right or lower neighbour differs by more than 8% in luma; count edge pixels that appear or vanish
        var edge = new bool[lit.Length];
        static float Lum(Color c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B + 1f;
        for (int y = 0; y < win.Height - 1; y++)
            for (int x = 0; x < win.Width - 1; x++)
            {
                float l0 = Lum(lit[y * win.Width + x]), l1 = Lum(lit[y * win.Width + x + 1]), l2 = Lum(lit[(y + 1) * win.Width + x]);
                edge[y * win.Width + x] = MathF.Max(l0, l1) / MathF.Min(l0, l1) > 1.08f || MathF.Max(l0, l2) / MathF.Min(l0, l2) > 1.08f;
            }
        int changed = 0;
        if (_prevEdge != null && _prevEdge.Length == edge.Length)
            for (int i = 0; i < edge.Length; i++) if (edge[i] != _prevEdge[i]) changed++;
        _prevEdge = edge;
        var hp = Proj(RenderPos(_world.Hero).X, 0, RenderPos(_world.Hero).Z);
        if (tick >= 100 && tick <= 340)
            _traceOut.WriteLine($"{_traceFrame},{tick},{_alpha:F1},{_ox:F0},{_oy:F0},{hp.X:F2},{hp.Y:F2},{bdx},{bdy},{changed},{PhysX(_ox):F0},{PhysY(_oy):F0},{PhysX(ProjI(RenderPos(_world.Hero).X, 0, RenderPos(_world.Hero).Z).X):F0},{PhysY(ProjI(RenderPos(_world.Hero).X, 0, RenderPos(_world.Hero).Z).Y):F0},{HeroLag().X:F3},{HeroLag().Y:F3}");
        if (tick > 340) { _traceOut.Dispose(); Exit(); }
        GraphicsDevice.SetRenderTarget(null);
        base.Draw(gameTime);
    }
    bool[]? _prevEdge;
    // where a target pixel column / row is drawn on the screen (physical px, relative to the visible rectangle)
    int PhysX(float tx) => (int)((tx - Margin) * _scale) + _shiftX;
    int PhysY(float ty) => (int)((ty - Margin) * _scale) + _shiftY;

    static void Save(RenderTarget2D rt, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var fs = File.Create(path);
        rt.SaveAsPng(fs, rt.Width, rt.Height);
        Console.WriteLine("SHOT " + path);
    }
}
