using System;
using System.Collections.Generic;
using System.Linq;
using System.IO.Abstractions;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using static Game.Client.SceneMetrics;

namespace Game.Client;

/// <summary>
/// Milestone 3: the lit room. Colour, normal and height are drawn in separate passes into low-res targets
/// (no multiple render targets on Android), a light pass shades them, glows are added, and the result is
/// scaled up by a whole number with point sampling. Reads state from Core; holds no game rules.
/// </summary>
public sealed partial class LookGame : Microsoft.Xna.Framework.Game
{
    // ---------------- constants ----------------

    const float MaxTexelValue = 255f; // largest value of one 8-bit channel
    const float RoundHalfUp = 0.5f; // added before the byte cast so the cast rounds half up

    // Torches hang on the room-side face of their wall tile: half a tile from the tile centre. The light sits a bit further out.
    const float TorchMountOffsetUnits = 0.5f;
    const float TorchFlameHeightUnits = 1.85f; // above the floor; the flame sprite and the jitter trace window sit here

    // Seconds per frame when no real frame time applies: the first frame, and the jitter trace (a fixed 60 Hz display).
    const float DefaultFrameSeconds = 1f / 60f;
    const float MinFrameSeconds = 1f / 240f; // clamp of the measured frame time: a stall must not teleport the camera
    const float MaxFrameSeconds = 0.1f;

    const int LiveLogFrameInterval = 60; // live frames between ACTIVE log lines: about one a second at 60 Hz

    // Window shapes. A live desktop window gets the phone's shape (2340 x 1080 = 390 internal px wide at height 176).
    const float DesktopWindowHeightPx = 704f;
    const int ScreenshotWindowWidthPx = 1024; // the reference images are 1024 wide
    const float PhoneInternalWidthPx = 390f; // 2340 px wide phone / (1080 px high / 176 internal px, rounded down to a whole scale of 6); valid at the default height 176 only
    const int MinInternalWidthPx = 64; // a window narrower than this still gets a usable target

    // Glow textures are sized for the sprite scale. 40 is the pixels per unit they were designed at.
    const float EffectReferencePpu = 40f;
    const int MinFireballGlowSize = 5;
    const int FireballGlowBaseSize = 28; // px at the reference scale: about 10 px at 22 px characters
    const int MinBurstGlowSize = 9;
    const int BurstGlowBaseSize = 25;
    const float BurstScale = 1.4f; // burst and flash are drawn this much larger than the base size
    const int MinTrailGlowSize = 3;
    const int TrailSizeNumerator = 3; // the trail is 3/4 of the fireball; keep the multiply before the divide (integer maths)
    const int TrailSizeDenominator = 4;
    const int FlashGlowSize = 33;

    // Glow colour ramps, centre to edge, RGBA bytes. Hand-tuned to the look; changing one changes the screenshots.
    static readonly Color[] _fireballRamp = { new(255, 250, 210, 255), new(255, 205, 80, 255), new(255, 125, 25, 255), new(190, 45, 10, 255) };
    static readonly Color[] _fireballTrailRamp = { new(255, 190, 70, 255), new(230, 100, 25, 255), new(140, 40, 10, 255) };
    static readonly Color[] _flashRamp = { new(255, 255, 235, 255), new(255, 230, 140, 220), new(255, 170, 60, 140) };
    static readonly Color[] _burstRamp = { new(255, 230, 150, 200), new(255, 160, 50, 120), new(200, 80, 20, 70) };

    // Screenshot files: the overlay shot sits beside the tune auto shot.
    const string TuneOverlayShotSuffix = "-overlay";

    static int InternalHeight => Options.InternalHeight;

    readonly string? _shotPrefix;
    readonly bool _debugPasses;
    SpriteBatch _spriteBatch = null!;
    Effect _spriteEffect = null!;
    Effect _litEffect = null!;
    Sheets _sheets = null!;
    RenderTarget2D _colour = null!;
    RenderTarget2D _normal = null!;
    RenderTarget2D _height = null!;
    RenderTarget2D _lit = null!;
    Texture2D _wallHeightTexture = null!;
    Texture2D _fireball = null!;
    Texture2D _fireballTrail = null!;
    Texture2D _flame = null!;
    Texture2D _burst = null!;
    Texture2D _flash = null!;
    Texture2D _pixel = null!;
    int _internalWidth; // set by CreateTargets
    int _scale; // whole-number upscale of the internal image, set by CreateTargets
    readonly Camera _cam = new();
    readonly TimeProvider _time = TimeProvider.System;
    readonly StepCadence _cadence;
    FrameRecorder _recorder = null!; // made in LoadContent, once the session exists
    Hud _hud = null!;
    PlayController _play = null!; // made in LoadContent, once the session exists
    readonly List<PointerState> _touches = new(); // one frame's touches, reused
    /// <summary>Pixels per world unit; the sprite JSON sets it, and the camera holds it.</summary>
    float Ppu => _cam.Ppu;
    // Scales effects whose size is given in pixels (glows, flames) to the sprite scale; set in LoadContent.
    float _pixelEffectScale;

    WorldSession _session = null!;
    Anim _anim = null!;
    int _shotIndex;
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
    (float X, float Y) HeroLag()
    {
        var heroPos = RenderPos(_session.World.Hero);
        return _cam.Lag(heroPos.X, heroPos.Z);
    }
    int _shadowCasterCount;    // casters sent to the shader this frame
    float _frameSeconds = DefaultFrameSeconds;

    static readonly Torch[] NoTorches = Array.Empty<Torch>();
    static Torch[] TorchesOf(LoadedMap map) => map.Objects
        .Where(o => o.Type == MapObjectTypes.Torch)
        .Select(TorchOf)
        .ToArray();

    static Torch TorchOf(MapObject torchObject)
    {
        var direction = torchObject.Facing.Direction();
        return new Torch((int)MathF.Floor(torchObject.Pos.X), (int)MathF.Floor(torchObject.Pos.Z), direction.X, direction.Z);
    }
    readonly LoadedMap _loadedMap;
    readonly string _mapFileName;
    // LookGame is the composition root: it creates the real file system here and hands it to the code that reads files.
    readonly IFileSystem _fileSystem = new FileSystem();
    readonly Torch[] _torches;
    Torch[] ActiveTorches => Options.StressMode ? NoTorches : _torches;
    // lighting: light = ambient + sum(colour * max(0, n.l) / (1 + Atten * d^2) * shadow), then stepped to Levels
    // Light colours are linear RGB multipliers where 1 is full white; above 1 they overexpose and the level steps clip them.
    // Hand-tuned (torches warm orange, fire a little hotter); changing them changes every lit screenshot.
    static readonly Vector3 _torchLightColour = new(3.2f, 1.6f, 0.65f);
    static readonly Vector3 _fireLightColour = new(4.0f, 1.7f, 0.5f);
    // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
    readonly Tune _tune = new();
    TuneController _tuneController = null!; // made in LoadContent, in tune mode only
    KeyboardState _keyboard;
    KeyboardState _keyboardPrev;
    static int[] ShotTicks => Options.ShotTickOverride ?? FixedScene.ShotTicks;

    public LookGame(string? shotPrefix = null, bool debugPasses = false)
    {
        _shotPrefix = shotPrefix;
        _cadence = new StepCadence(_time);
        _debugPasses = debugPasses;
        _mapFileName = Options.MapFile ?? (UseFixedScene ? Rooms.ScreenshotMap : Rooms.LiveMap);
        _loadedMap = Rooms.Load(_mapFileName);
        _torches = TorchesOf(_loadedMap);
        // Screenshots keep the old 1024-wide window (reference images). A live desktop window gets the phone's shape (2340 x 1080
        // = 390 internal px wide at height 176), so it shows the same amount of room as the phone and not a narrower, more zoomed view.
        int windowHeight = InternalHeight * Math.Max(1, (int)MathF.Round(DesktopWindowHeightPx / InternalHeight));
        int windowWidth = shotPrefix != null ? ScreenshotWindowWidthPx : (int)(PhoneInternalWidthPx * InternalHeight / Options.DefaultInternalHeight) * (windowHeight / InternalHeight);
        // The manager registers itself with the game; nothing else needs to read it.
        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = Options.WindowSize?.X ?? windowWidth,
            PreferredBackBufferHeight = Options.WindowSize?.Y ?? windowHeight,
        };
        IsMouseVisible = true; // desktop: draw the pointer (Android ignores it)
        IsFixedTimeStep = shotPrefix == null;
        Content.RootDirectory = "Content";
    }

    protected override void LoadContent()
    {
        RejectJitterTraceWithoutTorches();
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _spriteEffect = Content.Load<Effect>("Sprite");
        _litEffect = Content.Load<Effect>("Lit");
        _sheets = new Sheets(Content);
        _cam.Ppu = _sheets.Ppu;
        _pixelEffectScale = Ppu / EffectReferencePpu;
        _session = new WorldSession(NewWorld, Smooth, HandleWorldEvent, _shotPrefix != null ? Console.Out : null);
        _recorder = new FrameRecorder(_time, Console.Out, _cam, _session, enabled: _shotPrefix == null && !Options.TuneMode, logFrames: Options.LogCommands, showFps: Options.ShowFps,
            logCamera: Options.CamLog, StressRun(), _torches.Select(torch => (torch.TileX + TileCentreUnits, torch.TileZ + TileCentreUnits)).ToArray());
        _anim = new Anim(_sheets);
        if (Options.TuneMode) IsFixedTimeStep = true;

        CreateHeightTexture();
        CreateGlowTextures();
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        CreateTargets();
        _hud = new Hud(_spriteBatch, _pixel);
        InitPlay();
        ApplyTuneOptions();
        if (Options.TuneMode) _tuneController = new TuneController(_tune.All, _tune.Line, Options.TuneStartTick, _fileSystem, _time, Console.Out);
        if (Options.TuneMode && Options.TuneStartTick > 0) SetTick(Options.TuneStartTick);
    }

    StressRunInfo? StressRun() => Options.Stress.HasValue
        ? new StressRunInfo(Options.Stress.Value, Options.StressWarmup, Options.StressSeconds, Options.StressLoad, Options.InternalHeight, StressInfo.MapKeys(Rooms.StressMap, StressWorld.Room))
        : null;

    /// <summary>
    /// The jitter trace measures the first torch's pool, so it needs one. Checked here, before the trace file is created, under the same
    /// condition as Draw uses to run the trace (it does not run in tune mode, where --jitter-trace stays ignored).
    /// </summary>
    void RejectJitterTraceWithoutTorches()
    {
        bool traceWillRun = Options.JitterTrace != null && !Options.TuneMode;
        if (traceWillRun && _torches.Length == 0) throw new InputFormatException(Options.JitterTraceOption, $"map '{_mapFileName}' has no torch for the trace to measure");
    }

    /// <summary>One red texel per map tile holding the wall height (0..MaxWallHeightUnits units over 0..255); the light shader samples it for shadows.</summary>
    void CreateHeightTexture()
    {
        var map = _session.World.Map;
        _wallHeightTexture = new Texture2D(GraphicsDevice, map.Width, map.Depth);
        var texels = new Color[map.Width * map.Depth];
        for (int z = 0; z < map.Depth; z++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                texels[z * map.Width + x] = new Color(EncodeMapHeight(map.HeightAt(x, z)), 0, 0);
            }
        }
        _wallHeightTexture.SetData(texels);
    }

    /// <summary>Map tile height to a byte, rounding half up (the cast truncates after the added half).</summary>
    static byte EncodeMapHeight(float heightUnits) => (byte)Math.Min(MaxTexelValue, heightUnits / MaxWallHeightUnits * MaxTexelValue + RoundHalfUp);

    /// <summary>Sprite height or lift to a byte, rounding half to even (MathF.Round) and clamping. Not the same rounding as <see cref="EncodeMapHeight"/>; the screenshots depend on each.</summary>
    static byte EncodeSpriteHeight(float heightUnits) => (byte)Math.Clamp((int)MathF.Round(heightUnits / MaxWallHeightUnits * MaxTexelValue), 0, (int)MaxTexelValue);

    void CreateGlowTextures()
    {
        _fireball = Glow.Blob(GraphicsDevice, FireballSize, _fireballRamp);
        _fireballTrail = Glow.Blob(GraphicsDevice, Math.Max(MinTrailGlowSize, FireballSize * TrailSizeNumerator / TrailSizeDenominator) | 1, _fireballTrailRamp);
        _flash = Glow.Blob(GraphicsDevice, FlashGlowSize, _flashRamp);
        _burst = Glow.Blob(GraphicsDevice, BurstSize, _burstRamp);
        _flame = Glow.Flame(GraphicsDevice, _pixelEffectScale);
    }

    /// <summary>Applies --tune-values (or the tune log, for --tune-set file) and then --tune-set, so a set overrides the file. Throws on bad input before the first frame.</summary>
    void ApplyTuneOptions()
    {
        var knownNames = _tune.All.Select(param => param.Name).ToHashSet();
        foreach (var setting in TuneStartSettings.Load(_fileSystem, Options.TuneSet, Options.TuneValues, knownNames))
        {
            SetTuneParam(setting);
        }
    }

    void SetTuneParam(TuneSetting setting)
    {
        // The parser has already checked the name against this list, so exactly one parameter matches.
        _tune.All.Single(param => param.Name == setting.Name).Value = setting.Value;
    }

    // The glow sizes scale with the sprite scale; |1 keeps them odd so they have a centre pixel.
    int FireballSize => Math.Max(MinFireballGlowSize, (int)MathF.Round(FireballGlowBaseSize * _pixelEffectScale)) | 1;
    int BurstSize => Math.Max(MinBurstGlowSize, (int)MathF.Round(BurstGlowBaseSize * _pixelEffectScale * BurstScale)) | 1;

    void CreateTargets()
    {
        int backBufferWidth = GraphicsDevice.PresentationParameters.BackBufferWidth;
        int backBufferHeight = GraphicsDevice.PresentationParameters.BackBufferHeight;
        _scale = Math.Max(1, backBufferHeight / InternalHeight);
        _internalWidth = Math.Max(MinInternalWidthPx, backBufferWidth / _scale);
        _colour?.Dispose();
        _normal?.Dispose();
        _height?.Dispose();
        _lit?.Dispose();
        _cam.Configure(_cam.Ppu, _internalWidth, InternalHeight, _scale, Margin);
        _colour = NewTarget();
        _normal = NewTarget();
        _height = NewTarget();
        _lit = NewTarget();
    }

    RenderTarget2D NewTarget() => new(GraphicsDevice, RenderTargetWidth, RenderTargetHeight, false, SurfaceFormat.Color, DepthFormat.None);

    // ---------------- simulation ----------------

    bool UseFixedScene => Options.TuneMode || (_shotPrefix != null && Options.PlayScript == null);
    bool Playing => !UseFixedScene;
    readonly StressBot _stressBot = new();

    void InitPlay()
    {
        if (_shotPrefix == null) TouchPanel.EnableMouseTouchPoint = true;
        IReadOnlyList<ScriptStep> script = Options.PlayScript != null ? PlayScriptParser.Parse(Options.PlayScript) : Array.Empty<ScriptStep>();
        _play = new PlayController(_session, _cam, ViewSize, Options.Density, () => Options.SafeBottom, () => _cadence.Alpha, script, RestartPlay, Console.Out,
            logPointer: Options.LogCommands, logCommands: _shotPrefix != null || Options.LogCommands);
    }

    void RestartPlay()
    {
        _session.Restart();
        _anim = new Anim(_sheets);
        _cadence.ResetAccumulator();
        _play.ResetAfterRestart();
    }

    (int Width, int Height) ViewSize()
    {
        if (_shotPrefix != null) return (_internalWidth * _scale, InternalHeight * _scale);
        var presentation = GraphicsDevice.PresentationParameters;
        return (presentation.BackBufferWidth, presentation.BackBufferHeight);
    }

    /// <summary>Live: hand this frame's touches and the mouse to the play controller.</summary>
    void PollPointer()
    {
        _touches.Clear();
        foreach (var touch in TouchPanel.GetState()) _touches.Add(new PointerState(touch.Id, PhaseOf(touch.State), (int)touch.Position.X, (int)touch.Position.Y));
        var mouse = Mouse.GetState();
        _play.Poll(_touches, mouse.LeftButton == ButtonState.Pressed, mouse.X, mouse.Y);
    }

    static PointerPhase PhaseOf(TouchLocationState state) => state switch
    {
        TouchLocationState.Pressed => PointerPhase.Down,
        TouchLocationState.Moved => PointerPhase.Move,
        TouchLocationState.Released => PointerPhase.Up,
        _ => PointerPhase.Cancel, // Invalid: the touch was cancelled
    };

    /// <summary>Tune mode: a new world stepped to the tick. The anim is replaced first, so the rebuild's events feed the new one.</summary>
    void SetTick(int tick)
    {
        _anim = new Anim(_sheets);
        _session.Rebuild(tick, SubmitCommandsForThisTick);
    }

    bool WasPressed(Keys key) => _keyboard.IsKeyDown(key) && _keyboardPrev.IsKeyUp(key);

    TuneKeys ReadTuneKeys() => new(
        EscapePressed: WasPressed(Keys.Escape),
        UpPressed: WasPressed(Keys.Up),
        DownPressed: WasPressed(Keys.Down),
        LeftPressed: WasPressed(Keys.Left),
        RightPressed: WasPressed(Keys.Right),
        LeftHeld: _keyboard.IsKeyDown(Keys.Left),
        RightHeld: _keyboard.IsKeyDown(Keys.Right),
        ShiftHeld: _keyboard.IsKeyDown(Keys.LeftShift) || _keyboard.IsKeyDown(Keys.RightShift),
        CtrlHeld: _keyboard.IsKeyDown(Keys.LeftControl) || _keyboard.IsKeyDown(Keys.RightControl),
        ResetPressed: WasPressed(Keys.R),
        PrintPressed: WasPressed(Keys.P),
        ShotPressed: WasPressed(Keys.S),
        TorchesPressed: WasPressed(Keys.L),
        PresetTickPressed: WasPressed(Keys.F),
        StartTickPressed: WasPressed(Keys.T));

    void UpdateTune(GameTime gameTime)
    {
        _cadence.Tune();
        _keyboardPrev = _keyboard;
        _keyboard = Keyboard.GetState();
        if (!IsActive) return;
        var update = _tuneController.Update(ReadTuneKeys(), gameTime.ElapsedGameTime.TotalSeconds);
        if (update.Exit)
        {
            Exit();
            return;
        }
        foreach (int tick in update.RebuildTicks) SetTick(tick);
    }

    void StepWorld()
    {
        _session.Step(SubmitCommandsForThisTick);
    }

    void SubmitCommandsForThisTick()
    {
        if (!UseFixedScene)
        {
            SubmitPlayCommands();
            return;
        }
        foreach (var command in FixedScene.CommandsAt(_session.World.TickCount)) _session.World.Submit(command);
    }

    void SubmitPlayCommands()
    {
        if (!Options.StressMode)
        {
            _play.Tick();
            return;
        }
        foreach (var command in _stressBot.Next(_session.World)) _session.World.Submit(command);
    }

    void HandleWorldEvent(WorldEvent worldEvent)
    {
        _anim.OnEvent(worldEvent);
        if (Playing) _play.OnWorldEvent(worldEvent);
    }

    protected override void Update(GameTime gameTime)
    {
        if (Options.TuneMode) UpdateTune(gameTime);
        else if (_shotPrefix != null) UpdateScreenshot();
        else UpdateLive(gameTime);
        base.Update(gameTime);
    }

    void UpdateScreenshot()
    {
        if (Options.JitterTrace != null)
        {
            UpdateJitterTrace();
            return;
        }
        _cadence.Screenshot(StepWorld);
    }

    /// <summary>Two display frames per tick, like a 60 Hz window on a 30 Hz Core.</summary>
    void UpdateJitterTrace()
    {
        _cadence.Trace(StepWorld);
    }

    // Frames updated in live mode with logging on; the ACTIVE line prints on every 60th.
    int _liveLogFrames;

    void LogActiveOncePerInterval()
    {
        bool isDue = _liveLogFrames % LiveLogFrameInterval == 0;
        _liveLogFrames++;
        if (isDue) Console.WriteLine($"ACTIVE {IsActive} touches {TouchPanel.GetState().Count} mouse {Mouse.GetState().LeftButton}");
    }

    void UpdateLive(GameTime gameTime)
    {
        // Pause the demo while the window is not in focus (it also stops burning CPU on a shared laptop).
        if (Options.LogCommands) LogActiveOncePerInterval();
        if (!IsActive)
        {
            if (Playing) _play.CancelPointer();
            _cadence.HoldAlpha();
            return;
        }
        // R restarts the demo from tick 0 (live demo only): a fresh World from the same setup.
        _keyboardPrev = _keyboard;
        _keyboard = Keyboard.GetState();
        if (WasPressed(Keys.R)) RestartPlay();
        if (Playing && !Options.StressMode) PollPointer();
        _cadence.Live(gameTime.ElapsedGameTime.TotalSeconds, StepWorld);
    }

    // ---------------- projection ----------------

    static Vector3 ToScene(float wx, float y, float wz)
    {
        var scenePos = Camera.ToScene(wx, y, wz);
        return new Vector3(scenePos.X, scenePos.Y, scenePos.Z);
    }

    /// <summary>Where an entity is drawn: between its previous and current tick position in the smooth modes, else its tick position.</summary>
    Vec3 RenderPos(Entity entity)
    {
        return _session.RenderPos(entity, _cadence.Alpha);
    }

    void PlaceCamera()
    {
        var (focusX, focusZ) = Smooth ? SmoothCameraFocus() : LegacyCameraFocus();
        _cam.Place(focusX, focusZ, Smooth && !Options.NoSubpixel);
    }

    /// <summary>The old look: the midpoint between the hero and the first banshee, or the --focus override.</summary>
    (float X, float Z) LegacyCameraFocus()
    {
        if (Options.FocusOverride.HasValue) return (Options.FocusOverride.Value.X, Options.FocusOverride.Value.Y);
        var hero = _session.World.Hero.Pos;
        Vec3 other = hero;
        foreach (var entity in _session.World.Entities)
        {
            if (entity.Kind != EntityKind.Banshee) continue;
            other = entity.Pos;
            break;
        }
        return ((hero.X + other.X) / 2, (hero.Z + other.Z) / 2);
    }

    /// <summary>
    /// Locked on the interpolated hero position (no smoothing: the entities already move smoothly, and an eased camera only
    /// lags behind him and creeps after he stops). Leaning towards a banshee uses a weight that eases only when she appears or dies.
    /// </summary>
    (float X, float Z) SmoothCameraFocus()
    {
        var heroPos = RenderPos(_session.World.Hero);
        bool bansheeAlive = false;
        Entity? banshee = null;
        foreach (var entity in _session.World.Entities)
        {
            if (entity.Kind != EntityKind.Banshee) continue;
            banshee = entity;
            bansheeAlive = entity.IsAlive;
            break;
        }
        var leanTarget = banshee != null ? RenderPos(banshee) : heroPos;
        (float, float)? focusOverride = Options.FocusOverride.HasValue ? (Options.FocusOverride.Value.X, Options.FocusOverride.Value.Y) : null;
        return _cam.SmoothFocus(heroPos.X, heroPos.Z, banshee != null, bansheeAlive, leanTarget.X, leanTarget.Z, _frameSeconds, Options.EnemyBias, Options.CamTau, focusOverride);
    }

    protected override void Draw(GameTime gameTime)
    {
        var presentation = GraphicsDevice.PresentationParameters;
        if (presentation.BackBufferHeight / InternalHeight != _scale || presentation.BackBufferWidth / _scale != _internalWidth) CreateTargets();
        _cadence.FrameDrawn();
        long drawStart = _time.GetTimestamp();
        _frameSeconds = Options.JitterTrace != null ? DefaultFrameSeconds : Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, MinFrameSeconds, MaxFrameSeconds);
        float fractionalTick = _session.World.TickCount + _cadence.Alpha;
        PlaceCamera();
        _recorder.RecordFrame(drawStart, _cadence.Alpha, _scale, _shadowCasterCount, _cadence.TakeStepMs);
        BuildSceneTimed(fractionalTick);
        DrawLitScene(fractionalTick);
        PresentToBackBuffer(presentation);
        _recorder.DrawFinished(ElapsedMs(drawStart, _time.GetTimestamp()));
        if (Options.TuneMode)
        {
            DrawTuneFrame(gameTime);
            return;
        }
        if (Options.JitterTrace != null)
        {
            RecordJitterFrame(gameTime);
            return;
        }
        SaveReferenceShotIfDue();
        base.Draw(gameTime);
    }

    /// <summary>Milliseconds between two timestamps of the clock.</summary>
    double ElapsedMs(long startTimestamp, long endTimestamp) => Timing.ElapsedMs(startTimestamp, endTimestamp, _time.TimestampFrequency);

    void BuildSceneTimed(float fractionalTick)
    {
        long sceneStart = _time.GetTimestamp();
        BuildScene(fractionalTick);
        _recorder.SceneBuilt(ElapsedMs(sceneStart, _time.GetTimestamp()));
        if (Playing) _play.BuildHitBoxes();
    }

    /// <summary>Colour, normal and height passes, the light pass, then the glows and the aim overlay, all in the low-res targets.</summary>
    void DrawLitScene(float fractionalTick)
    {
        DrawPass(_colour, RenderPass.Colour);
        DrawPass(_normal, RenderPass.Normal);
        DrawPass(_height, RenderPass.Height);
        LightPass(fractionalTick);
        GraphicsDevice.SetRenderTarget(_lit);
        Overlays(fractionalTick);
        if (Playing) PlayOverlay(fractionalTick);
    }

    void PresentToBackBuffer(PresentationParameters presentation)
    {
        Present(null, presentation.BackBufferWidth, presentation.BackBufferHeight);
        if (Playing) _hud.Draw(presentation.BackBufferWidth, presentation.BackBufferHeight, _session.World, _play.HeroDead, _play.ChestBanner);
        if (Options.ShowFps && _recorder.FpsText.Length > 0) DrawFps(presentation.BackBufferWidth);
    }

    /// <summary>Tune mode: count frames, take a shot on request (S key) or automatically on frame 3 (--tune-shot), then draw the overlay.</summary>
    void DrawTuneFrame(GameTime gameTime)
    {
        bool autoShotFrame = _tuneController.FrameDrawn();
        bool autoShot = Options.TuneAutoShot != null && autoShotFrame;
        if (_tuneController.TakeShotRequest() || autoShot)
        {
            SaveTuneShot(autoShot);
        }
        DrawTuneOverlay();
        base.Draw(gameTime);
    }

    void SaveTuneShot(bool autoShot)
    {
        int shotWidth = _internalWidth * _scale;
        int shotHeight = InternalHeight * _scale;
        using (var shotTarget = new RenderTarget2D(GraphicsDevice, shotWidth, shotHeight, false, SurfaceFormat.Color, DepthFormat.None))
        {
            Present(shotTarget, shotWidth, shotHeight);
            string path = autoShot ? Options.TuneAutoShot! : _tuneController.NextShotPath();
            Save(shotTarget, path);
            ReportShot(path);
            if (autoShot) SaveTuneOverlayShot(shotTarget, path);
        }
        GraphicsDevice.SetRenderTarget(null);
        if (autoShot) Exit();
    }

    /// <summary>Trial aid: the tune overlay as drawn, saved beside the auto shot.</summary>
    void SaveTuneOverlayShot(RenderTarget2D shotTarget, string shotPath)
    {
        GraphicsDevice.SetRenderTarget(shotTarget);
        DrawTuneOverlay();
        string overlayPath = shotPath.Replace(ShotFiles.PngExtension, TuneOverlayShotSuffix + ShotFiles.PngExtension);
        Save(shotTarget, overlayPath);
        ReportShot(overlayPath);
    }

    /// <summary>Screenshot mode: when the clock reaches the next requested tick, save the frame (and the passes) and move on; exit after the last.</summary>
    void SaveReferenceShotIfDue()
    {
        if (_shotPrefix == null) return;
        if (_shotIndex >= ShotTicks.Length) return;
        if (_session.ShotClock != ShotTicks[_shotIndex]) return;
        int shotWidth = _internalWidth * _scale;
        int shotHeight = InternalHeight * _scale;
        using (var shotTarget = new RenderTarget2D(GraphicsDevice, shotWidth, shotHeight, false, SurfaceFormat.Color, DepthFormat.None))
        {
            Present(shotTarget, shotWidth, shotHeight);
            if (Playing) _hud.Draw(shotWidth, shotHeight, _session.World, _play.HeroDead, _play.ChestBanner);
            string shotPath = $"{_shotPrefix}-t{_session.ShotClock:D3}{ShotFiles.PngExtension}";
            Save(shotTarget, shotPath);
            ReportShot(shotPath);
            if (_debugPasses) SaveDebugPasses();
        }
        GraphicsDevice.SetRenderTarget(null);
        _shotIndex++;
        if (_shotIndex >= ShotTicks.Length) Exit();
    }

    void SaveDebugPasses()
    {
        SavePass(_colour, RenderPass.Colour);
        SavePass(_normal, RenderPass.Normal);
        SavePass(_height, RenderPass.Height);
    }

    void SavePass(RenderTarget2D target, RenderPass pass)
    {
        string path = $"{_shotPrefix}-t{_session.ShotClock:D3}-{pass.FileLabel}{ShotFiles.PngExtension}";
        Save(target, path);
        ReportShot(path);
    }
}
