using System;
using System.Collections.Generic;
using System.Linq;
using System.IO.Abstractions;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Game.Client.Cameras;
using static Game.Client.SceneMetrics;

namespace Game.Client;

/// <summary>
/// The shell of the game: it builds the classes that own the state (world session, play controller, draw list, painters,
/// frame recorder) and runs the MonoGame loop; what differs between kinds of run is its <see cref="RunMode"/>. Drawing is
/// <see cref="FramePainter"/> and <see cref="OverlayPainter"/>; it holds no game rules.
/// </summary>
public sealed class LookGame : Microsoft.Xna.Framework.Game
{
    // ---------------- constants ----------------

    /// <summary>True once the run has ended itself (last shot taken, trace finished, tune exit). A test that drives frames by hand stops on it; <c>Run()</c> stops on its own.</summary>
    public bool IsFinished { get; private set; }

    void FinishRun()
    {
        IsFinished = true;
        Exit();
    }

    readonly DisplaySettings _display;
    readonly RunMode _mode;
    SpriteBatch _spriteBatch = null!;
    Sheets _sheets = null!;
    // Smooth (live play and the jitter trace): interpolated entity positions, a following camera and the torch flicker applied
    // after the brightness quantisation.
    readonly bool _smooth;
    readonly Camera _cam;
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

    public LookGame(DisplaySettings display, CameraSettings camera, RunMode mode, IFileSystem? fileSystem = null)
    {
        _display = display;
        _fileSystem = fileSystem ?? new FileSystem();
        _mode = mode;
        _smooth = camera.Smooth;
        _cam = CameraFactory.Create(camera);
        _cadence = new StepCadence(_time);
        _mapFileName = Options.MapFile ?? (mode.UsesFixedScene ? Rooms.ScreenshotMap : Rooms.LiveMap);
        _loadedMap = Rooms.Load(_mapFileName);
        _torches = TorchesOf(_loadedMap);
        // The manager registers itself with the game; nothing else needs to read it.
        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = display.WindowWidthPx,
            PreferredBackBufferHeight = display.WindowHeightPx,
        };
        IsMouseVisible = true; // desktop: draw the pointer (Android ignores it)
        IsFixedTimeStep = !mode.Offscreen;
        Content.RootDirectory = "Content";
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _sheets = new Sheets(Content);
        _cam.Ppu = _sheets.Ppu;
        _session = new WorldSession(NewWorld, _smooth, HandleWorldEvent, _mode.Offscreen ? Console.Out : null);
        _recorder = new FrameRecorder(_time, Console.Out, _cam, _session, enabled: _mode.RecordsFrames, logFrames: Options.LogCommands, showFps: Options.ShowFps,
            logCamera: Options.CamLog, StressRun(), _torches.Select(torch => (torch.TileX + TileCentreUnits, torch.TileZ + TileCentreUnits)).ToArray());
        _anim = new Anim(_sheets);
        _drawList = new DrawListBuilder<Sheet>(new SheetSprites(_sheets, () => _anim), Anim.DirIndex, _cam, _session, ActiveTorches, Options.TorchDirOffset);

        _painter = new FramePainter(GraphicsDevice, Content, _spriteBatch, _cam, _session, _tune, ActiveTorches, _fileSystem, _display.InternalHeightPx, _smooth,
            Options.Stress, Options.StressLoad, Options.LoadAdditive, Options.NoFlicker);
        _hud = new Hud(_spriteBatch, _painter.Pixel);
        _overlays = new OverlayPainter(_spriteBatch, _painter.Pixel, _cam, _session, () => Options.SafeTop, Options.Density);
        InitPlay();
        _tune.Set(TuneStartSettings.Load(_fileSystem, Options.TuneSet, Options.TuneValues, _tune.Names));
        _mode.Start(new RunParts(GraphicsDevice, _painter, _overlays, _session, _cam, _cadence, _tune, _fileSystem, _time, _torches, _mapFileName, _display.InternalHeightPx,
            StepWorld, SetTick, RestartPlay, PollPointer, () => _play.CancelPointer(), DrawShotHud, FinishRun));
    }

    void DrawShotHud(int width, int height)
    {
        if (Playing) _hud.Draw(width, height, _session.World, _play.HeroDead, _play.ChestBanner);
    }

    StressRunInfo? StressRun() => Options.Stress.HasValue
        ? new StressRunInfo(Options.Stress.Value, Options.StressWarmup, Options.StressSeconds, Options.StressLoad, _display.InternalHeightPx, StressInfo.MapKeys(Rooms.StressMap, StressWorld.Room))
        : null;

    // ---------------- simulation ----------------

    bool Playing => !_mode.UsesFixedScene;
    readonly StressBot _stressBot = new();

    void InitPlay()
    {
        if (!_mode.Offscreen) TouchPanel.EnableMouseTouchPoint = true;
        IReadOnlyList<ScriptStep> script = Options.PlayScript != null ? PlayScriptParser.Parse(Options.PlayScript) : Array.Empty<ScriptStep>();
        _play = new PlayController(_session, _cam, ViewSize, Options.Density, () => Options.SafeBottom, () => _cadence.Alpha, script, RestartPlay, Console.Out,
            logPointer: Options.LogCommands, logCommands: _mode.Offscreen || Options.LogCommands);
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
        if (_mode.Offscreen) return (_painter.InternalWidth * _painter.Scale, _display.InternalHeightPx * _painter.Scale);
        var presentation = GraphicsDevice.PresentationParameters;
        return (presentation.BackBufferWidth, presentation.BackBufferHeight);
    }

    /// <summary>Live: hand this frame's touches and the mouse to the play controller, unless the stress bot drives.</summary>
    void PollPointer()
    {
        if (Options.StressMode) return;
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

    void StepWorld()
    {
        _session.Step(SubmitCommandsForThisTick);
    }

    void SubmitCommandsForThisTick()
    {
        if (Playing)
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
        _mode.Update(gameTime, IsActive);
        base.Update(gameTime);
    }

    // ---------------- projection ----------------

    /// <summary>Where an entity is drawn: between its previous and current tick position in the smooth modes, else its tick position.</summary>
    Vec3 RenderPos(Entity entity)
    {
        return _session.RenderPos(entity, _cadence.Alpha);
    }

    protected override void Draw(GameTime gameTime)
    {
        _painter.EnsureTargetsFit();
        _cadence.FrameDrawn();
        long drawStart = _time.GetTimestamp();
        float frameSeconds = _mode.FrameSeconds(gameTime);
        float fractionalTick = _session.World.TickCount + _cadence.Alpha;
        _cam.Follow(_session.World.Hero, _session.World.Entities, RenderPos, frameSeconds);
        _recorder.RecordFrame(drawStart, _cadence.Alpha, _painter.Scale, _painter.ShadowCasterCount, _cadence.TakeStepMs);
        BuildSceneTimed(fractionalTick);
        DrawLitScene(fractionalTick);
        PresentToBackBuffer();
        _recorder.DrawFinished(ElapsedMs(drawStart, _time.GetTimestamp()));
        _mode.AfterPresent();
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

    // ---------------- stress ----------------

    World NewWorld() => Options.Stress.HasValue ? StressWorld.Create(Options.Stress.Value) : new World(_loadedMap.ToSetup(Rooms.Seed));
}
