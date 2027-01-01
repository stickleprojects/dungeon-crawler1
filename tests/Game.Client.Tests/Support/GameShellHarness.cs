using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Microsoft.Xna.Framework;
using Game.Client.Audio;
using Game.Client.Cameras;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Client.Rendering.Lighting;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Tests.Support;

/// <summary>
/// Runs <see cref="GameShell"/> in this process on the private Xvfb (see <see cref="HeadlessDisplay"/>) with a mock file system and a captured console. The shell is the composition root, so the end-to-end run is how its draw code is reached.
/// </summary>
sealed class GameShellHarness : IDisposable
{
    /// <summary>Frames a live-mode run draws: enough to pass the first ACTIVE and FRAMES log lines and a few steps.</summary>
    public const int LiveFrames = 5;
    /// <summary>Bound for a run that must end itself: the longest (the screenshot clock to tick 370, two display frames a tick in the trace) is well below it.</summary>
    const int MaxFramesToEnd = 5000;

    readonly TextWriter _console = Console.Out;
    readonly StringWriter _output = new();

    public MockFileSystem FileSystem { get; } = new();
    /// <summary>What the launcher asked for; a test sets it before it runs.</summary>
    public GameOptions Options { get; set; } = new();
    /// <summary>The speakers and saved choices a launcher would hand in; none unless a test sets them.</summary>
    public PlayerDevices? Devices { get; set; }
    /// <summary>Where the game reads its level files from; the repo's own unless a test sets it.</summary>
    public ILevelFiles LevelSource { get; set; } = new EmbeddedLevelFiles();
    public string Output => _output.ToString();
    /// <summary>Dates the saves a run writes.</summary>
    public FakeClock SaveClock { get; } = new(SampleSaves.Date);
    /// <summary>A live run opens on the start screen. The harness answers it before the first frame with a new game in the first slot, unless a test wants the screen.</summary>
    public bool LeaveStartScreenUp { get; set; }

    public GameShellHarness(HeadlessDisplay display)
    {
        ArgumentNullException.ThrowIfNull(display); // a harness without the private display could open a window on the real one
        Console.SetOut(_output);
    }

    /// <summary>
    /// Run that ends itself (screenshots, trace, tune auto shot): frames are driven by hand until the game says it is finished. A second <c>Game.Run()</c>
    /// in one process crashes the native SDL layer, so no test calls it.
    /// </summary>
    public void RunToEnd(string? shotPrefix, bool debugPasses = false)
    {
        using var game = NewGame(shotPrefix, debugPasses);
        using var release = new TextureRelease(game);
        for (int frame = 0; !game.IsFinished; frame++)
        {
            if (frame >= MaxFramesToEnd) throw new InvalidOperationException($"the run did not finish within {MaxFramesToEnd} frames");
            game.RunOneFrame();
        }
    }

    /// <summary><see cref="RunToEnd"/>, then the first saved picture decoded into pixels, row by row (decoding needs the run's graphics device).</summary>
    public Color[] RunToEndAndRead(string shotPrefix)
    {
        using var game = NewGame(shotPrefix);
        using var release = new TextureRelease(game);
        for (int frame = 0; !game.IsFinished; frame++)
        {
            if (frame >= MaxFramesToEnd) throw new InvalidOperationException($"the run did not finish within {MaxFramesToEnd} frames");
            game.RunOneFrame();
        }
        using var file = FileSystem.File.OpenRead(FileSystem.AllFiles.Single(path => path.EndsWith(ShotFiles.PngExtension)));
        using var picture = Texture2D.FromStream(game.GraphicsDevice, file);
        var pixels = new Color[picture.Width * picture.Height];
        picture.GetData(pixels);
        return pixels;
    }

    /// <summary><see cref="RunToEnd"/>, then the lights the last frame sent to the light shader.</summary>
    public LightBuffer RunToEndAndReadLights(string shotPrefix)
    {
        using var game = NewGame(shotPrefix);
        using var release = new TextureRelease(game);
        for (int frame = 0; !game.IsFinished; frame++)
        {
            if (frame >= MaxFramesToEnd) throw new InvalidOperationException($"the run did not finish within {MaxFramesToEnd} frames");
            game.RunOneFrame();
        }
        return game.Running.Lights;
    }

    /// <summary>A live run of one frame, then <paramref name="read"/> with the game and its graphics device still alive.</summary>
    public T RunOneFrameThen<T>(Func<GameShell, T> read)
    {
        using var game = NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.RunOneFrame();
        return read(game);
    }

    /// <summary>Live or tune run: draws a fixed number of frames, then stops.</summary>
    public void RunFrames(int frames, string? shotPrefix = null)
    {
        using var game = NewGame(shotPrefix);
        using var release = new TextureRelease(game);
        game.RunOneFrame();
        for (int frame = 1; frame < frames; frame++) game.RunOneFrame();
    }

    /// <summary>A live run of one frame, then whether the running game had released its atlas before and after it was disposed on its own, the device still alive.</summary>
    public (bool Before, bool After) AtlasReleasedAroundDisposeAfterOneFrame()
    {
        using var game = NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.RunOneFrame();
        bool before = game.Running.IsAtlasReleased;
        game.Running.Dispose();
        return (before, game.Running.IsAtlasReleased);
    }

    /// <summary>A live or stress run of one frame, then whether the running game draws the version label.</summary>
    public bool ShowsVersionAfterOneFrame()
    {
        using var game = NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.RunOneFrame();
        return game.Running.ShowsVersion;
    }

    /// <summary>A live run of one frame, then the presentation parameters the device was made with.</summary>
    public PresentationParameters PresentationAfterOneFrame()
    {
        using var game = NewGame(shotPrefix: null);
        using var release = new TextureRelease(game);
        game.RunOneFrame();
        return game.GraphicsDevice.PresentationParameters.Clone();
    }

    public GameShell NewGame(string? shotPrefix, bool debugPasses = false)
    {
        var game = new GameShell(DisplaySettingsFor(shotPrefix), CameraSettingsFor(shotPrefix), ModeFor(shotPrefix, debugPasses), Options, new SafeArea(), FileSystem, LevelSource, Devices, SaveClock);
        if (!LeaveStartScreenUp) game.StartMenu?.PickNewGameInFirstSlot();
        return game;
    }

    /// <summary>The display a launcher would choose from the <see cref="Options"/>.</summary>
    DisplaySettings DisplaySettingsFor(string? shotPrefix) => DisplaySettingsFactory.Create(Options.Render.InternalHeightPx, shotPrefix != null, Options.Render.WindowSize);

    RunMode ModeFor(string? shotPrefix, bool debugPasses) =>
        RunModeFactory.FromOptions(Options.Run, Options.Diagnostics, ScreenshotSettingsFactory.FromOptions(Options.Run, shotPrefix, debugPasses));

    CameraSettings CameraSettingsFor(string? shotPrefix) => CameraSettingsFactory.FromOptions(Options.Render, Options.Run, shotPrefix != null);

    public void Dispose() => Console.SetOut(_console);
}
