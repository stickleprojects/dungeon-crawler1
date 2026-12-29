using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Client.Audio;
using Game.Client.Cameras;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Menu;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Client.Diagnostics.Stress;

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
    readonly IReadOnlyList<Level> _playableLevels; // every listed level, in play order; else the one the run names or draws
    Balance _balance; // at the file's difficulty until one is chosen on the start screen
    readonly ILevelFiles _levels;
    readonly float _density;
    StartScreen? _startScreen; // only while the player is being asked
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
        _displaySettings = displaySettings;
        _options = options;
        _safeArea = safeArea;
        _fileSystem = fileSystem ?? new FileSystem();
        _mode = mode;
        _smooth = cameraSettings.Smooth;
        _camera = CameraFactory.Create(cameraSettings);
        // Levels are not on the injected file system (a test hands in a mock one): the default is the folder beside the executable.
        _levels = levelFiles ?? FolderLevelFiles.BesideExecutable();
        _density = options.Render.Density;
        try
        {
            // The level list is read only by a run that plays its levels: one that names no map and draws no room of its own.
            string? namedMap = options.Run.MapFile ?? (mode.UsesFixedScene ? Rooms.ScreenshotMap : null);
            var order = namedMap == null && !options.Stress.Spec.HasValue ? LevelListLoader.Read(_levels) : null;
            // Made before the maps are loaded, which it times.
            _levelShown = new LevelShownReport(TimeProvider.System, ProcessStart.Utc(), Console.Out);
            var mapCheck = new MapCheck(Console.Out, options.Run.StrictMaps);
            // A stress run has its own seed, so that its ring of enemies stays where earlier results had it.
            bool playersGame = RunChoice.PersonPlays(mode.IsPlayed, options.Run, options.Stress.Spec.HasValue);
            _devices = playersGame ? devices : null; // nobody else listens or changes settings
            var choice = RunChoice.For(options.Run, playersGame,
                repeatableSeed: options.Stress.Spec.HasValue ? StressWorld.Seed : Rooms.Seed, freshSeed: () => (ulong)Random.Shared.NextInt64());
            _seed = choice.Seed;
            _balance = BalanceFile.Load(options.Run.BalanceFile, _fileSystem, _levels, choice.Difficulty);
            if (RunChoice.AsksOnStartScreen(options.Run, playersGame)) StartMenu = new StartMenu(_balance.Difficulty,
                order?.MapFileNames.Select(name => new LevelChoice(name, order.LineNumberOf(name))).ToArray());
            if (options.Stress.Spec.HasValue) _stress = new StressRun(options.Stress.Spec.Value, new StressWorld(mapCheck.Check(Level.Load(Rooms.StressMap, _fileSystem, _levels))));
            // A stress run draws its own room, whatever map it names.
            if (order != null) _playableLevels = LevelListLoader.LoadInOrder(order, _levels, mapCheck, _balance, _seed);
            else if (namedMap != null) _playableLevels = [mapCheck.Check(Level.Load(namedMap, _fileSystem, _levels))];
            else _playableLevels = [_stress!.Room.Level];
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

    /// <summary>The start screen's choice; null when this run asks for none.</summary>
    internal StartMenu? StartMenu { get; }

    /// <summary>The built game; there is none before <see cref="LoadContent"/>, or while the start screen is up.</summary>
    internal RunningGame Running => _running ?? throw new InvalidOperationException("the game is not built yet");

    /// <summary>The level picked on the start screen; the first where nobody was asked.</summary>
    Level RunLevel => _playableLevels[StartMenu?.SelectedLevelIndex ?? 0];

    protected override void LoadContent()
    {
        _levelShown.StageDone(LoadStage.Device);
        if (StartMenu != null && StartMenu.Chosen == null) _startScreen = new StartScreen(GraphicsDevice, StartMenu, _density, Console.Out);
        else StartGame();
    }

    /// <summary>Builds the game, at the level and difficulty chosen on the start screen where the player was asked.</summary>
    void StartGame()
    {
        var chosen = StartMenu?.Chosen;
        if (chosen != null) _balance = BalanceFile.Load(_options.Run.BalanceFile, _fileSystem, _levels, chosen);
        // A game on a level picked here loads no state yet, so it starts with a new hero's; any other run keeps the map's weapons.
        _running = RunningGameBuilder.BuildAndStart(new RunningGameRequest(GraphicsDevice, Content, _displaySettings, _camera, _smooth, _mode, RunLevel,
            StartingHero: StartMenu?.Levels.Count > 0 ? HeroState.NewHero(_balance) : null, _balance, _seed, _stress, _options, _safeArea, _fileSystem, FinishRun, _levelShown.StageDone, _devices));
        _levelShown.StageDone(LoadStage.Setup);
    }

    protected override void Update(GameTime gameTime)
    {
        if (_startScreen == null) Running.Update(gameTime, IsActive);
        else UpdateStartScreen(_startScreen);
        base.Update(gameTime);
    }

    void UpdateStartScreen(StartScreen startScreen)
    {
        if (!startScreen.IsReadyToLoad)
        {
            startScreen.Update(IsActive);
            return;
        }
        _levelShown.WaitDone();
        _startScreen = null;
        startScreen.Dispose();
        StartGame();
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_startScreen == null) Running.Draw(gameTime);
        else _startScreen.Draw(GraphicsDevice.PresentationParameters.BackBufferWidth, GraphicsDevice.PresentationParameters.BackBufferHeight);
        base.Draw(gameTime);
    }

    // The base call presents the frame, so the level is on screen once it returns.
    protected override void EndDraw()
    {
        base.EndDraw();
        if (_running != null) _levelShown.FramePresented((_stress?.Room.Level ?? RunLevel).FileName); // a stress run draws its own room
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _startScreen?.Dispose();
            _running?.Dispose();
        }
        base.Dispose(disposing);
    }

    void FinishRun()
    {
        IsFinished = true;
        Exit();
    }
}
