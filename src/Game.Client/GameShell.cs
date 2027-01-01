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
using Game.Client.Saves;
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
    readonly CameraSettings _launchCameraSettings;
    Camera _camera; // a new one for each level
    int _playingLevelIndex;
    readonly LevelTransition _transition = new();
    LoadingScreen? _levelLoadingScreen; // only while one level replaces another
    readonly IReadOnlyList<Level> _playableLevels; // every listed level, in play order; else the one the run names or draws
    Balance _balance; // at the file's difficulty until one is chosen on the start screen
    readonly ILevelFiles _levels;
    readonly float _density;
    readonly HeroState? _launchHero; // the hero the launch named; every level starts him so
    StartScreen? _startScreen; // only while the player is being asked
    readonly ulong _seed;
    ActiveSaveSlot? _activeSaveSlot; // in memory only where the run writes nothing; null where a win leads nowhere
    readonly SaveSlotManager? _saveSlots; // null where the start screen offers no slots
    readonly TimeProvider _saveTimeProvider;
    readonly StressRun? _stress; // stress runs only
    // The listed levels, in a run a person plays through them: there a win leads on to the next one. Null where it does not.
    readonly IReadOnlyList<LevelChoice>? _campaignLevels;
    readonly bool _isPersonPlaying; // then levels are loaded again by the shell, and not restarted in place
    readonly DeveloperConfig? _developerConfig; // read only where a win leads on, so that only there can it matter
    bool _isReturnToStartRequested;
    readonly GameOptions _options;
    readonly SafeArea _safeArea;
    LevelShownReport _levelShown; // a new one for each level
    // The shell creates the real file system (unless a test hands it another) and passes it to the code that reads files.
    readonly IFileSystem _fileSystem;
    readonly PlayerDevices? _devices;
    RunningGame? _running; // made in LoadContent: it needs the graphics device and the content

    /// <param name="devices">The speakers, the saved choices and the saved games, for a game somebody plays; null = none is touched.</param>
    /// <param name="saveTimeProvider">Dates the saved games; null = the system's clock.</param>
    /// <param name="newGameSeed">The seed of a played run whose launch names none; null = a random one.</param>
    public GameShell(DisplaySettings displaySettings, CameraSettings cameraSettings, RunMode mode, GameOptions options, SafeArea safeArea, IFileSystem? fileSystem = null, ILevelFiles? levelFiles = null, PlayerDevices? devices = null, TimeProvider? saveTimeProvider = null, Func<ulong>? newGameSeed = null)
    {
        _saveTimeProvider = saveTimeProvider ?? TimeProvider.System;
        _displaySettings = displaySettings;
        _options = options;
        _safeArea = safeArea;
        _fileSystem = fileSystem ?? new FileSystem();
        _mode = mode;
        _smooth = cameraSettings.Smooth;
        _launchCameraSettings = cameraSettings;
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
            _devices = playersGame ? devices?.WithLazySound() : null; // nobody else listens or changes settings
            var choice = RunChoice.For(options.Run, playersGame,
                repeatableSeed: options.Stress.Spec.HasValue ? StressWorld.Seed : Rooms.Seed, freshSeed: newGameSeed ?? (() => (ulong)Random.Shared.NextInt64()));
            _seed = choice.Seed;
            _isPersonPlaying = playersGame;
            if (playersGame && order != null)
            {
                _campaignLevels = order.MapFileNames.Select(name => new LevelChoice(name, order.LineNumberOf(name))).ToArray();
                _developerConfig = DeveloperConfig.Load(_levels);
            }
            _balance = BalanceFile.Load(options.Run.BalanceFile, _fileSystem, _levels, choice.Difficulty);
            // Read now, so that a bad one stops the launch and not the first level.
            string? heroJson = options.Run.HeroStartStateJson;
            if (heroJson != null) _launchHero = HeroStateJson.Parse(heroJson, _balance);
            if (RunChoice.AsksOnStartScreen(options.Run, playersGame))
            {
                // Only a normal game saves: a run that names its map or its hero leaves the slots alone.
                if (_campaignLevels != null && heroJson == null)
                    _saveSlots = new SaveSlotManager(_devices?.SaveSlotStore ?? new MemorySaveSlotTextStore(), _balance, _campaignLevels, Console.Out);
                StartMenu = CreateStartMenu();
            }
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
    internal StartMenu? StartMenu { get; private set; }

    /// <summary>The built game; there is none before <see cref="LoadContent"/>, or while the start screen is up.</summary>
    internal RunningGame Running => _running ?? throw new InvalidOperationException("the game is not built yet");

    Level RunLevel => _playableLevels[_playingLevelIndex];

    StartMenu CreateStartMenu() => new(_balance.Difficulty, _campaignLevels, _saveSlots);

    /// <summary>
    /// Asks for the level at this place in the play order, the running one included, to be loaded in place of it. The change is made
    /// between frames, so this may be called from within an update.
    /// </summary>
    internal void RequestLevelLoad(int levelIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(levelIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(levelIndex, _playableLevels.Count);
        if (_running == null && !_transition.IsTransitioning) throw new InvalidOperationException("no level is running to be replaced");
        _transition.Request(levelIndex);
    }

    protected override void LoadContent()
    {
        _levelShown.StageDone(LoadStage.Device);
        if (StartMenu != null && StartMenu.Chosen == null) _startScreen = new StartScreen(GraphicsDevice, StartMenu, _density, Console.Out);
        else StartPickedLevel();
    }

    /// <summary>Builds the game at the level picked on the start screen; the first where nobody was asked.</summary>
    void StartPickedLevel()
    {
        var chosen = StartMenu?.Chosen;
        _playingLevelIndex = chosen?.LevelIndex ?? 0;
        int? slotNumber = chosen?.SlotNumber;
        if (_saveSlots != null && slotNumber != null)
            _activeSaveSlot = new ActiveSaveSlot(_saveSlots, slotNumber.Value, _campaignLevels!, chosen!.Difficulty, _seed, chosen.Save,
                _saveTimeProvider, Console.Out, _developerConfig!.ReplayOverwritesNextLevelState);
        else if (_campaignLevels != null) _activeSaveSlot = CreateInMemorySaveSlot(_campaignLevels, chosen?.Difficulty ?? _balance.Difficulty);
        StartGame();
    }

    /// <summary>For a run that goes from level to level but must not write the player's files: the hero is carried in memory.</summary>
    ActiveSaveSlot CreateInMemorySaveSlot(IReadOnlyList<LevelChoice> levels, Difficulty difficulty)
    {
        const int onlySlotNumber = 1;
        var saveSlots = new SaveSlotManager(new MemorySaveSlotTextStore(), _balance, levels, Console.Out);
        return new ActiveSaveSlot(saveSlots, onlySlotNumber, levels, difficulty, _seed, savedProgress: null, _saveTimeProvider, Console.Out,
            _developerConfig!.ReplayOverwritesNextLevelState);
    }

    /// <summary>Builds the game, at the level and difficulty chosen on the start screen where the player was asked.</summary>
    void StartGame()
    {
        var chosen = StartMenu?.Chosen;
        if (chosen != null) _balance = BalanceFile.Load(_options.Run.BalanceFile, _fileSystem, _levels, chosen.Difficulty);
        // One load path, for the first load, a retry and the next level alike: the new hero's state overlaid with what was saved for the
        // level, all of it, a part or none. The launch's hero wins over a saved one. With nothing saved, a run with no levels to pick
        // from keeps the map's weapons.
        var level = RunLevel;
        var startingHero = _launchHero
            ?? _activeSaveSlot?.GetHeroState(level.FileName)
            ?? (StartMenu?.Levels.Count > 0 ? HeroState.NewHero(_balance) : null);
        var saveSlot = _activeSaveSlot;
        Action<HeroState>? onLevelWon = saveSlot == null ? null : state => saveSlot.RecordLevelWon(level.FileName, state);
        var winTapDestination = _campaignLevels == null ? WinScreenTapDestination.ReplayLevel
            : _playingLevelIndex + 1 < _campaignLevels.Count ? WinScreenTapDestination.NextLevel
            : WinScreenTapDestination.StartScreen;
        Action? requestLeaveWonLevel = winTapDestination switch
        {
            WinScreenTapDestination.NextLevel => () => RequestLevelLoad(_playingLevelIndex + 1),
            WinScreenTapDestination.StartScreen => RequestReturnToStart,
            _ => null,
        };
        Action? requestLevelReload = _isPersonPlaying ? () => RequestLevelLoad(_playingLevelIndex) : null;
        _running = RunningGameBuilder.BuildAndStart(new RunningGameRequest(GraphicsDevice, Content, _displaySettings, _camera, _smooth, _mode, level,
            startingHero, _balance, saveSlot?.Seed ?? _seed, _stress, _options, _safeArea, _fileSystem, FinishRun, _levelShown.StageDone, _devices, onLevelWon,
            requestLevelReload, requestLeaveWonLevel, winTapDestination));
        _levelShown.StageDone(LoadStage.Setup);
    }

    // Only noted: the tap that asks for it arrives in the middle of the running game's update.
    // A reload already asked for in the same update (R with the tap) stands: both at once would leave one pending behind the start screen.
    void RequestReturnToStart() => _isReturnToStartRequested = !_transition.IsTransitioning;

    protected override void Update(GameTime gameTime)
    {
        if (_isReturnToStartRequested) UnloadLevelAndShowStartScreen();
        else if (_startScreen != null) UpdateStartScreen(_startScreen);
        else if (_transition.IsTransitioning) ContinueTransition();
        else Running.Update(gameTime, IsActive);
        base.Update(gameTime);
    }

    void UpdateStartScreen(StartScreen startScreen)
    {
        if (!startScreen.IsReadyToLoad)
        {
            _mode.ApplyFrameInputToStartMenu(startScreen, IsActive);
            return;
        }
        _levelShown.WaitDone();
        _startScreen = null;
        startScreen.Dispose();
        StartPickedLevel();
    }

    void ContinueTransition()
    {
        _mode.DiscardInputOnLevelChange();
        if (_transition.TakeTeardown(out int nextLevelIndex)) UnloadLevel(nextLevelIndex);
        else if (_transition.TryTakeNextLevel(out int levelIndex)) StartLevel(levelIndex);
    }

    void UnloadLevel(int nextLevelIndex)
    {
        _running?.Dispose();
        _running = null;
        // The level's sheets and shaders. The same level again needs them all, so a retry keeps them.
        if (nextLevelIndex != _playingLevelIndex) Content.Unload();
    }

    /// <summary>Goes back to where the launch began, with the slots as they are saved now.</summary>
    void UnloadLevelAndShowStartScreen()
    {
        _isReturnToStartRequested = false;
        _running?.Dispose();
        _running = null;
        Content.Unload();
        _activeSaveSlot = null;
        BeginLevelReport();
        StartMenu = CreateStartMenu();
        _startScreen = new StartScreen(GraphicsDevice, StartMenu, _density, Console.Out);
    }

    /// <summary>The report of a level loaded after the first: the maps and the device are ready already.</summary>
    void BeginLevelReport()
    {
        _levelShown = new LevelShownReport(TimeProvider.System, ProcessStart.Utc(), Console.Out);
        _levelShown.StageDone(LoadStage.Level);
        _levelShown.StageDone(LoadStage.Device);
    }

    /// <summary>Starts a level as at launch, but for the loading of the maps, which is done: a new camera, a new report and a new running game.</summary>
    void StartLevel(int levelIndex)
    {
        _levelLoadingScreen?.Dispose();
        _levelLoadingScreen = null;
        BeginLevelReport();
        _camera = CameraFactory.Create(_launchCameraSettings);
        if (levelIndex != _playingLevelIndex) Content.Unload(); // a later request may have changed the level since its teardown
        _playingLevelIndex = levelIndex;
        StartGame();
        ResetElapsedTime(); // the load is not time played
    }

    protected override void Draw(GameTime gameTime)
    {
        var presentation = GraphicsDevice.PresentationParameters;
        if (_startScreen != null) _startScreen.Draw(presentation.BackBufferWidth, presentation.BackBufferHeight);
        else if (_transition.IsTransitioning) DrawLoadingFrame(presentation.BackBufferWidth, presentation.BackBufferHeight);
        else Running.Draw(gameTime);
        base.Draw(gameTime);
    }

    void DrawLoadingFrame(int width, int height)
    {
        _levelLoadingScreen ??= new LoadingScreen(GraphicsDevice);
        _levelLoadingScreen.Draw(width, height, _density);
        _transition.CountDrawnFrame();
    }

    // The base call presents the frame, so the level is on screen once it returns.
    protected override void EndDraw()
    {
        base.EndDraw();
        if (_running != null && !_transition.IsTransitioning) _levelShown.FramePresented((_stress?.Room.Level ?? RunLevel).FileName); // a stress run draws its own room
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _startScreen?.Dispose();
            _running?.Dispose();
            _levelLoadingScreen?.Dispose();
        }
        base.Dispose(disposing);
    }

    void FinishRun()
    {
        IsFinished = true;
        Exit();
    }
}
