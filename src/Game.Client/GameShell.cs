using System;
using System.IO.Abstractions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Game.Core.Balancing;
using Game.Client.Audio;
using Game.Client.Cameras;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Client.Runs;

namespace Game.Client;

/// <summary>
/// The shell of the game and its composition root: it loads the level, sets up the window, builds the <see cref="RunningGame"/>
/// once content can be loaded and hands it the MonoGame loop. What differs between kinds of run is its <see cref="RunMode"/>. It holds no game rules.
/// </summary>
public sealed class GameShell : Microsoft.Xna.Framework.Game
{
    readonly DisplaySettings _displaySettings;
    readonly RunMode _mode;
    readonly bool _smooth;
    readonly Camera _camera;
    readonly Level _level;
    readonly Balance _balance;
    readonly ulong _seed;
    readonly StressRun? _stress; // stress runs only
    readonly GameOptions _options;
    readonly SafeArea _safeArea;
    readonly LevelShownReport _levelShown;
    // The shell creates the real file system (unless a test hands it another) and passes it to the code that reads files.
    readonly IFileSystem _fileSystem;
    readonly PlayerDevices? _devices;
    RunningGame? _running; // made in LoadContent: it needs the graphics device and the content

    /// <param name="devices">The speakers and the saved choices, for a game somebody plays; null = neither is touched.</param>
    public GameShell(DisplaySettings displaySettings, CameraSettings cameraSettings, RunMode mode, GameOptions options, SafeArea safeArea, IFileSystem? fileSystem = null, ILevelFiles? levelFiles = null, PlayerDevices? devices = null)
    {
        _devices = devices;
        _displaySettings = displaySettings;
        _options = options;
        _safeArea = safeArea;
        _fileSystem = fileSystem ?? new FileSystem();
        _mode = mode;
        _smooth = cameraSettings.Smooth;
        _camera = CameraFactory.Create(cameraSettings);
        // Levels are not on the injected file system (a test hands in a mock one): the default is the folder beside the executable.
        ILevelFiles levels = levelFiles ?? FolderLevelFiles.BesideExecutable();
        string mapFile = options.Run.MapFile ?? (mode.UsesFixedScene ? Rooms.ScreenshotMap : Rooms.LiveMap);
        // Made before the load, which it times. A stress run draws its own room, not the level of the map above.
        _levelShown = new LevelShownReport(TimeProvider.System, ProcessStart.Utc(), options.Stress.Spec.HasValue ? Rooms.StressMap : mapFile, Console.Out);
        try
        {
            var mapCheck = new MapCheck(Console.Out, options.Run.StrictMaps);
            // A stress run has its own seed, so that its ring of enemies stays where earlier results had it.
            var choice = RunChoice.For(options.Run, playersGame: mode.IsPlayed && options.Run.PlayScript == null && !options.Stress.Spec.HasValue,
                repeatableSeed: options.Stress.Spec.HasValue ? StressWorld.Seed : Rooms.Seed, freshSeed: () => (ulong)Random.Shared.NextInt64());
            _seed = choice.Seed;
            _balance = BalanceFile.Load(options.Run.BalanceFile, _fileSystem, levels, choice.Difficulty);
            _level = mapCheck.Check(Level.Load(mapFile, _fileSystem, levels));
            if (options.Stress.Spec.HasValue) _stress = new StressRun(options.Stress.Spec.Value, new StressWorld(mapCheck.Check(Level.Load(Rooms.StressMap, _fileSystem, levels))));
            _levelShown.StageDone(LoadStage.Level);
        }
        catch
        {
            // The base class has made its platform already; a refused map must not leave it behind.
            Dispose();
            throw;
        }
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

    /// <summary>True once the run has ended itself (last shot taken, trace finished, tune exit). A test that drives frames by hand stops on it; <c>Run()</c> stops on its own.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>The built game; there is none before <see cref="LoadContent"/>.</summary>
    internal RunningGame Running => _running ?? throw new InvalidOperationException($"{nameof(LoadContent)} has not run yet");

    protected override void LoadContent()
    {
        _levelShown.StageDone(LoadStage.Device);
        _running = RunningGameBuilder.BuildAndStart(GraphicsDevice, Content, _displaySettings, _camera, _smooth, _mode, _level, _balance, _seed, _stress, _options, _safeArea, _fileSystem, FinishRun, _levelShown.StageDone, _devices);
        _levelShown.StageDone(LoadStage.Setup);
    }

    protected override void Update(GameTime gameTime)
    {
        Running.Update(gameTime, IsActive);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        Running.Draw(gameTime);
        base.Draw(gameTime);
    }

    // The base call presents the frame, so the level is on screen once it returns.
    protected override void EndDraw()
    {
        base.EndDraw();
        _levelShown.FramePresented();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _running?.Dispose();
        base.Dispose(disposing);
    }

    void FinishRun()
    {
        IsFinished = true;
        Exit();
    }
}
