using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;
using Game.Client.Cameras;
using Game.Client.Commands;
using Game.Client.Diagnostics;
using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Client.Tuning;

namespace Game.Client;

/// <summary>
/// The shell of the game: it builds the classes that own the state (world session, command source, draw list, painters,
/// frame recorder) and runs the MonoGame loop; what differs between kinds of run is its <see cref="RunMode"/>. Drawing is
/// <see cref="FramePainter"/> and <see cref="OverlayPainter"/>; it holds no game rules.
/// </summary>
public sealed class GameShell : Microsoft.Xna.Framework.Game
{
    // ---------------- constants ----------------

    /// <summary>True once the run has ended itself (last shot taken, trace finished, tune exit). A test that drives frames by hand stops on it; <c>Run()</c> stops on its own.</summary>
    public bool IsFinished { get; private set; }

    void FinishRun()
    {
        IsFinished = true;
        Exit();
    }

    readonly DisplaySettings _displaySettings;
    readonly RunMode _mode;
    SpriteBatch _spriteBatch = null!;
    Sheets _sheets = null!;
    // Smooth (live play and the jitter trace): interpolated entity positions, a following camera and the torch flicker applied
    // after the brightness quantisation.
    readonly bool _smooth;
    readonly Camera _camera;
    readonly TimeProvider _time = TimeProvider.System;
    readonly StepCadence _cadence;
    // Made once: a method group passed each frame would allocate a delegate each time.
    readonly Func<Entity, Vec3> _renderPos;
    readonly Func<double> _takeStepMs;
    FrameRecorder _recorder = null!; // made in LoadContent, once the session exists
    readonly DrawProfile _profile;
    FramePainter _painter = null!; // made in LoadContent: it needs the graphics device
    OverlayPainter _overlays = null!;
    DrawListBuilder<Sheet> _drawList = null!; // made in LoadContent, once the session and the anim exist
    CommandSource _commands = null!; // made in LoadContent, once the session and the painters exist
    WorldSession _session = null!;
    Anim _anim = null!;
    readonly Level _level;
    readonly StressWorld? _stress; // stress runs only
    // GameShell is the composition root: it creates the real file system (unless a test hands it another) and passes it to the code that reads files.
    readonly IFileSystem _fileSystem;
    // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
    readonly Tune _tune = new();

    public GameShell(DisplaySettings displaySettings, CameraSettings cameraSettings, RunMode mode, IFileSystem? fileSystem = null, ILevelFiles? levelFiles = null)
    {
        _displaySettings = displaySettings;
        _fileSystem = fileSystem ?? new FileSystem();
        _mode = mode;
        _smooth = cameraSettings.Smooth;
        _camera = CameraFactory.Create(cameraSettings);
        _cadence = new StepCadence(_time);
        _profile = new DrawProfile(_time);
        _renderPos = RenderPos;
        _takeStepMs = _cadence.TakeStepMs;
        // Levels are not on the injected file system (a test hands in a mock one): the default is the folder beside the executable.
        ILevelFiles levels = levelFiles ?? FolderLevelFiles.BesideExecutable();
        _level = Level.Load(Options.MapFile ?? (mode.UsesFixedScene ? Rooms.ScreenshotMap : Rooms.LiveMap), _fileSystem, levels);
        if (Options.StressMode) _stress = new StressWorld(Level.Load(Rooms.StressMap, _fileSystem, levels));
        // The manager registers itself with the game; nothing else needs to read it.
        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = displaySettings.WindowWidthPx,
            PreferredBackBufferHeight = displaySettings.WindowHeightPx,
            // Nothing tests or writes depth: draw order decides what is in front.
            PreferredDepthStencilFormat = DepthFormat.None,
        };
        IsMouseVisible = true; // desktop: draw the pointer (Android ignores it)
        IsFixedTimeStep = !mode.Offscreen;
        Content.RootDirectory = "Content";
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _sheets = new Sheets(Content);
        _camera.Ppu = _sheets.Ppu;
        _session = new WorldSession(NewWorld, _smooth, HandleWorldEvent, _mode.Offscreen ? Console.Out : null);
        _recorder = new FrameRecorder(_time, Console.Out, _camera, _session, enabled: _mode.RecordsFrames, logFrames: Options.LogCommands, showFps: Options.ShowFps,
            logCamera: Options.CamLog, MeasuredRun(), _level.TorchCentres, _profile.Allocations);
        _anim = new Anim(_sheets);
        // A stress run plays in its own room, where this level's torches mean nothing.
        IReadOnlyList<Torch> litTorches = Options.StressMode ? [] : _level.Torches;
        _drawList = new DrawListBuilder<Sheet>(new SheetSprites(_sheets, () => _anim), Anim.DirIndex, _camera, _session, litTorches, Options.TorchDirOffset);

        _painter = new FramePainter(GraphicsDevice, Content, _spriteBatch, _camera, _session, _tune, litTorches, _fileSystem, _displaySettings.InternalHeightPx, _smooth,
            Options.Stress, Options.StressLoad, Options.LoadAdditive, Options.NoFlicker, _profile.Parts);
        var atlas = new UiAtlas(GraphicsDevice);
        _overlays = new OverlayPainter(_spriteBatch, atlas, _camera, _session, () => Options.SafeTop, Options.Density);
        if (!_mode.Offscreen) TouchPanel.EnableMouseTouchPoint = true;
        _commands = CommandSourceFactory.Create(_mode, _session, _camera, new Hud(_spriteBatch, atlas), _overlays, ViewSize, () => _cadence.Alpha, Restart, _stress);
        _tune.Set(TuneStartSettings.Load(_fileSystem, Options.TuneSet, Options.TuneValues, _tune.Names));
        _mode.Start(new RunParts(GraphicsDevice, _painter, _overlays, _session, _camera, _cadence, _tune, _fileSystem, _time, _level, _displaySettings.InternalHeightPx,
            _commands, StepWorld, SetTick, Restart, FinishRun));
    }

    /// <summary>The run STRESS_SUMMARY is printed for: a stress run, or a normal run with logging on; null for any other run.</summary>
    MeasuredRunRecorder? MeasuredRun()
    {
        if (_stress == null && !Options.LogCommands) return null;
        var build = BuildStamp.Of(typeof(GameShell).Assembly);
        var info = _stress == null
            ? MeasuredRunInfo.ForNormalRun(_level, Options.StressWarmup, Options.StressSeconds, _displaySettings.InternalHeightPx, build)
            : new MeasuredRunInfo(Options.Stress!.Value, Options.StressWarmup, Options.StressSeconds, Options.StressLoad, _displaySettings.InternalHeightPx,
                _stress.Level.Keys(), build, IsStress: true);
        return new MeasuredRunRecorder(_time, Console.Out, _session, info, _profile, ViewSize);
    }

    // ---------------- simulation ----------------

    void Restart()
    {
        _session.Restart();
        _anim = new Anim(_sheets);
        _cadence.ResetAccumulator();
        _commands.Restart();
    }

    (int Width, int Height) ViewSize()
    {
        if (_mode.Offscreen) return (_painter.InternalWidth * _painter.Scale, _displaySettings.InternalHeightPx * _painter.Scale);
        var presentation = GraphicsDevice.PresentationParameters;
        return (presentation.BackBufferWidth, presentation.BackBufferHeight);
    }

    /// <summary>Tune mode: a new world stepped to the tick. The anim is replaced first, so the rebuild's events feed the new one.</summary>
    void SetTick(int tick)
    {
        _anim = new Anim(_sheets);
        _session.Rebuild(tick, SubmitCommands);
    }

    void StepWorld()
    {
        _session.Step(SubmitCommands);
    }

    // Not _commands.Submit itself: the source is made after the session, and a restart can happen inside it.
    void SubmitCommands() => _commands.Submit();

    void HandleWorldEvent(WorldEvent worldEvent)
    {
        _anim.OnEvent(worldEvent);
        _commands.OnWorldEvent(worldEvent);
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
        _profile.StartFrame();
        _painter.EnsureTargetsFit();
        _cadence.FrameDrawn();
        long drawStart = _time.GetTimestamp();
        float frameSeconds = _mode.FrameSeconds(gameTime);
        float fractionalTick = _session.World.TickCount + _cadence.Alpha;
        _camera.Follow(_session.World.Hero, _session.World.Entities, _renderPos, frameSeconds);
        _recorder.RecordFrame(drawStart, _cadence.Alpha, _painter.Scale, _painter.ShadowCasterCount, _takeStepMs);
        BuildSceneTimed(fractionalTick);
        DrawLitScene(fractionalTick);
        PresentToBackBuffer();
        _recorder.DrawFinished(ElapsedMs(drawStart, _time.GetTimestamp()));
        _profile.EndFrame(DrawCounts.Of(GraphicsDevice.Metrics));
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
        _commands.SceneBuilt();
    }

    /// <summary>The lit scene in the low-res targets, then the aim overlay on top of it.</summary>
    void DrawLitScene(float fractionalTick)
    {
        _painter.DrawScene(_drawList, fractionalTick, _cadence.Alpha);
        _commands.DrawAim(fractionalTick);
    }

    void PresentToBackBuffer()
    {
        _profile.Parts.Mark();
        _painter.PresentToBackBuffer();
        _profile.Parts.Lap(DrawPart.Present);
        var presentation = GraphicsDevice.PresentationParameters;
        _commands.DrawHud(presentation.BackBufferWidth, presentation.BackBufferHeight);
        if (Options.ShowFps && _recorder.FpsText.Length > 0) _overlays.DrawFps(_recorder.FpsText, presentation.BackBufferWidth);
        _profile.Parts.Lap(DrawPart.Hud);
    }

    // ---------------- stress ----------------

    World NewWorld() => _stress == null ? new World(_level.Setup(Rooms.Seed)) : _stress.Create(Options.Stress!.Value);
}
