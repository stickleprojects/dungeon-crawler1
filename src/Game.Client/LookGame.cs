using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using Game.Client.Diagnostics;
using Game.Client.Input;
using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Client.Tuning;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using static Game.Client.Rendering.SceneMetrics;

namespace Game.Client;

/// <summary>
/// The shell of the game: it builds the classes that own the state (world session, play controller, draw list, painters, tune controller,
/// frame recorder), runs the MonoGame loop and dispatches by mode (live, screenshot, jitter trace, tune). Drawing is <see cref="FramePainter"/>
/// and <see cref="OverlayPainter"/>; it holds no game rules.
/// </summary>
public sealed class LookGame : Microsoft.Xna.Framework.Game
{
    // ---------------- constants ----------------

    // Seconds per frame when no real frame time applies: the first frame, and the jitter trace (a fixed 60 Hz display).
    const float DefaultFrameSeconds = 1f / 60f;
    const float MinFrameSeconds = 1f / 240f; // clamp of the measured frame time: a stall must not teleport the camera
    const float MaxFrameSeconds = 0.1f;

    const int LiveLogFrameInterval = 60; // live frames between ACTIVE log lines: about one a second at 60 Hz

    // Window shapes. A live desktop window gets the phone's shape (2340 x 1080 = 390 internal px wide at height 176).
    const float DesktopWindowHeightPx = 704f;
    const int ScreenshotWindowWidthPx = 1024; // the reference images are 1024 wide
    const float PhoneInternalWidthPx = 390f; // 2340 px wide phone / (1080 px high / 176 internal px, rounded down to a whole scale of 6); valid at the default height 176 only

    // Screenshot files: the overlay shot sits beside the tune auto shot.
    const string TuneOverlayShotSuffix = "-overlay";

    static int InternalHeight => Options.InternalHeight;

    /// <summary>True once the run has ended itself (last shot taken, trace finished, tune exit). A test that drives frames by hand stops on it; <c>Run()</c> stops on its own.</summary>
    public bool IsFinished { get; private set; }

    void FinishRun()
    {
        IsFinished = true;
        Exit();
    }

    readonly string? _shotPrefix;
    readonly bool _debugPasses;
    SpriteBatch _spriteBatch = null!;
    Sheets _sheets = null!;
    readonly Camera _cam = new();
    readonly TimeProvider _time = TimeProvider.System;
    readonly StepCadence _cadence;
    FrameRecorder _recorder = null!; // made in LoadContent, once the session exists
    Hud _hud = null!;
    FramePainter _painter = null!; // made in LoadContent: it needs the graphics device
    OverlayPainter _overlays = null!;
    DrawListBuilder<Sheet> _drawList = null!; // made in LoadContent, once the session and the anim exist
    PlayController _play = null!; // made in LoadContent, once the session exists
    readonly List<PointerState> _touches = new(); // one frame's touches, reused
    WorldSession _session = null!;
    Anim _anim = null!;
    int _shotIndex;
    // Smooth presentation (live demo and the jitter trace): interpolated entity positions, a float smoothed camera and the
    // torch flicker applied after the brightness quantisation. Screenshot and tune modes keep the old look (pixel-identical).
    bool Smooth => !Options.LegacyLook && ((_shotPrefix == null && !Options.TuneMode) || Options.JitterTrace != null);
    /// <summary>The hero's offset from where the camera would hold him, in internal px (0 = locked on him; the enemy lean shows here too).</summary>
    (float X, float Y) HeroLag()
    {
        var heroPos = RenderPos(_session.World.Hero);
        return _cam.Lag(heroPos.X, heroPos.Z);
    }

    static readonly Torch[] _noTorches = Array.Empty<Torch>();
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
    // LookGame is the composition root: it creates the real file system (unless a test hands it another) and passes it to the code that reads files.
    readonly IFileSystem _fileSystem;
    readonly Torch[] _torches;
    Torch[] ActiveTorches => Options.StressMode ? _noTorches : _torches;
    // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
    readonly Tune _tune = new();
    TuneController _tuneController = null!; // made in LoadContent, in tune mode only
    KeyboardState _keyboard;
    KeyboardState _keyboardPrev;
    static int[] ShotTicks => Options.ShotTickOverride ?? FixedScene.ShotTicks;

    public LookGame(string? shotPrefix = null, bool debugPasses = false, IFileSystem? fileSystem = null)
    {
        _fileSystem = fileSystem ?? new FileSystem();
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
        _sheets = new Sheets(Content);
        _cam.Ppu = _sheets.Ppu;
        _session = new WorldSession(NewWorld, Smooth, HandleWorldEvent, _shotPrefix != null ? Console.Out : null);
        _recorder = new FrameRecorder(_time, Console.Out, _cam, _session, enabled: _shotPrefix == null && !Options.TuneMode, logFrames: Options.LogCommands, showFps: Options.ShowFps,
            logCamera: Options.CamLog, StressRun(), _torches.Select(torch => (torch.TileX + TileCentreUnits, torch.TileZ + TileCentreUnits)).ToArray());
        _anim = new Anim(_sheets);
        _drawList = new DrawListBuilder<Sheet>(new SheetSprites(_sheets, () => _anim), Anim.DirIndex, _cam, _session, ActiveTorches, Options.TorchDirOffset);
        if (Options.TuneMode) IsFixedTimeStep = true;

        _painter = new FramePainter(GraphicsDevice, Content, _spriteBatch, _cam, _session, _tune, ActiveTorches, _fileSystem, InternalHeight, Smooth,
            Options.Stress, Options.StressLoad, Options.LoadAdditive, Options.NoFlicker);
        _hud = new Hud(_spriteBatch, _painter.Pixel);
        _overlays = new OverlayPainter(_spriteBatch, _painter.Pixel, _cam, _session, () => Options.SafeTop, Options.Density);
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
        if (_shotPrefix != null) return (_painter.InternalWidth * _painter.Scale, InternalHeight * _painter.Scale);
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
            FinishRun();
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

    /// <summary>Where an entity is drawn: between its previous and current tick position in the smooth modes, else its tick position.</summary>
    Vec3 RenderPos(Entity entity)
    {
        return _session.RenderPos(entity, _cadence.Alpha);
    }

    void PlaceCamera(float frameSeconds)
    {
        var (focusX, focusZ) = Smooth ? SmoothCameraFocus(frameSeconds) : CameraFollow.LegacyFocus(_session.World.Hero.Pos, _session.World.Entities, FocusOverride());
        _cam.Place(focusX, focusZ, Smooth && !Options.NoSubpixel);
    }

    /// <summary>
    /// Locked on the interpolated hero position (no smoothing: the entities already move smoothly, and an eased camera only
    /// lags behind him and creeps after he stops). Leaning towards a banshee uses a weight that eases only when she appears or dies.
    /// </summary>
    (float X, float Z) SmoothCameraFocus(float frameSeconds)
    {
        var heroPos = RenderPos(_session.World.Hero);
        var lean = CameraFollow.LeanInputsOf(_session.World.Entities, heroPos, RenderPos);
        return _cam.SmoothFocus(heroPos.X, heroPos.Z, lean.HasEnemy, lean.EnemyAlive, lean.EnemyX, lean.EnemyZ, frameSeconds, Options.EnemyBias, Options.CamTau, FocusOverride());
    }

    static (float X, float Z)? FocusOverride() => Options.FocusOverride.HasValue ? (Options.FocusOverride.Value.X, Options.FocusOverride.Value.Y) : null;

    protected override void Draw(GameTime gameTime)
    {
        _painter.EnsureTargetsFit();
        _cadence.FrameDrawn();
        long drawStart = _time.GetTimestamp();
        float frameSeconds = Options.JitterTrace != null ? DefaultFrameSeconds : Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, MinFrameSeconds, MaxFrameSeconds);
        float fractionalTick = _session.World.TickCount + _cadence.Alpha;
        PlaceCamera(frameSeconds);
        _recorder.RecordFrame(drawStart, _cadence.Alpha, _painter.Scale, _painter.ShadowCasterCount, _cadence.TakeStepMs);
        BuildSceneTimed(fractionalTick);
        DrawLitScene(fractionalTick);
        PresentToBackBuffer();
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
        _drawList.Build(fractionalTick, _cadence.Alpha);
        _recorder.SceneBuilt(ElapsedMs(sceneStart, _time.GetTimestamp()));
        if (Playing) _play.BuildHitBoxes();
    }

    /// <summary>The lit scene in the low-res targets, then the aim overlay on top of it.</summary>
    void DrawLitScene(float fractionalTick)
    {
        _painter.DrawScene(_drawList, fractionalTick, _cadence.Alpha);
        if (Playing) _overlays.DrawPlay(_play, fractionalTick);
    }

    void PresentToBackBuffer()
    {
        _painter.PresentToBackBuffer();
        var presentation = GraphicsDevice.PresentationParameters;
        if (Playing) _hud.Draw(presentation.BackBufferWidth, presentation.BackBufferHeight, _session.World, _play.HeroDead, _play.ChestBanner);
        if (Options.ShowFps && _recorder.FpsText.Length > 0) _overlays.DrawFps(_recorder.FpsText, presentation.BackBufferWidth);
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
        _overlays.DrawTune(_tuneController.OverlayText());
        base.Draw(gameTime);
    }

    void SaveTuneShot(bool autoShot)
    {
        using (var shotTarget = _painter.BeginShot())
        {
            shotTarget.Present();
            string path = autoShot ? Options.TuneAutoShot! : _tuneController.NextShotPath();
            shotTarget.Save(path);
            ReportShot(path);
            if (autoShot) SaveTuneOverlayShot(shotTarget, path);
        }
        if (autoShot) FinishRun();
    }

    /// <summary>Trial aid: the tune overlay as drawn, saved beside the auto shot.</summary>
    void SaveTuneOverlayShot(FramePainter.ShotTarget shotTarget, string shotPath)
    {
        shotTarget.Activate();
        _overlays.DrawTune(_tuneController.OverlayText());
        string overlayPath = shotPath.Replace(ShotFiles.PngExtension, TuneOverlayShotSuffix + ShotFiles.PngExtension);
        shotTarget.Save(overlayPath);
        ReportShot(overlayPath);
    }

    /// <summary>Screenshot mode: when the clock reaches the next requested tick, save the frame (and the passes) and move on; exit after the last.</summary>
    void SaveReferenceShotIfDue()
    {
        if (_shotPrefix == null) return;
        if (_shotIndex >= ShotTicks.Length) return;
        if (_session.ShotClock != ShotTicks[_shotIndex]) return;
        using (var shotTarget = _painter.BeginShot())
        {
            shotTarget.Present();
            if (Playing) _hud.Draw(shotTarget.Width, shotTarget.Height, _session.World, _play.HeroDead, _play.ChestBanner);
            string shotPath = $"{_shotPrefix}-t{_session.ShotClock:D3}{ShotFiles.PngExtension}";
            shotTarget.Save(shotPath);
            ReportShot(shotPath);
            if (_debugPasses)
            {
                foreach (string passPath in _painter.SaveDebugPasses(_shotPrefix, _session.ShotClock)) ReportShot(passPath);
            }
        }
        _shotIndex++;
        if (_shotIndex >= ShotTicks.Length) FinishRun();
    }

    static void ReportShot(string path) => Console.WriteLine("SHOT " + path);

    // ---------------- stress and trace ----------------

    // The trace torch point: the first torch's tile, 1 unit further in z than its centre (it ignores facing; ROADMAP).
    const float TraceTorchDepthOffsetUnits = 1f;

    JitterAnalysis? _jitter; // made on the first trace frame, after that frame is drawn, as the trace file always was
    World NewWorld() => Options.Stress.HasValue ? StressWorld.Create(Options.Stress.Value) : new World(_loadedMap.ToSetup(Rooms.Seed));

    // Trial aid: per display frame, the camera origin, the hero's screen position, the measured scroll of the far wall
    // (best whole-pixel shift of the top rows of the colour target against the previous frame) and the torch-pool pixels.
    void RecordJitterFrame(GameTime gameTime)
    {
        _jitter ??= new JitterAnalysis(_fileSystem.File.CreateText(Options.JitterTrace!), _painter.InternalWidth, InternalHeight);
        int tick = _session.World.TickCount;
        var (scrollDx, scrollDy) = _jitter.MeasureWallScroll(_painter.ReadColourStrip(JitterAnalysis.StripRows));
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
            FinishRun();
        }
        GraphicsDevice.SetRenderTarget(null);
        base.Draw(gameTime);
    }

    /// <summary>Torch-pool pixels: a window on the lit target around the first torch flame, compared with the previous frame.</summary>
    int CountTorchEdgesMoved()
    {
        var flame = _cam.ProjI(_torches[0].TileX + TileCentreUnits, Torch.FlameHeightUnits, _torches[0].TileZ + TraceTorchDepthOffsetUnits);
        var window = _jitter!.TorchWindow(flame.X, flame.Y);
        return _jitter.CountTorchEdgesMoved(_painter.ReadLitWindow(window), window);
    }
}
