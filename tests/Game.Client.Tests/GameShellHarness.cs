using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Cameras;
using Game.Client.Rendering;
using Game.Client.Runs;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Tests;

/// <summary>
/// Runs <see cref="GameShell"/> in this process on the private Xvfb (see <see cref="HeadlessDisplay"/>) with a mock file system and a captured console,
/// and puts the static <see cref="Options"/> back afterwards. The shell is the composition root, so the end-to-end run is how its draw code is reached.
/// </summary>
sealed class GameShellHarness : IDisposable
{
    /// <summary>Frames a live-mode run draws: enough to pass the first ACTIVE and FRAMES log lines and a few steps.</summary>
    public const int LiveFrames = 5;
    /// <summary>Bound for a run that must end itself: the longest (the screenshot clock to tick 370, two display frames a tick in the trace) is well below it.</summary>
    const int MaxFramesToEnd = 5000;

    readonly OptionsSnapshot _options = new();
    readonly TextWriter _console = Console.Out;
    readonly StringWriter _output = new();

    public MockFileSystem FileSystem { get; } = new();
    public string Output => _output.ToString();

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
        for (int frame = 0; !game.IsFinished; frame++)
        {
            if (frame >= MaxFramesToEnd) throw new InvalidOperationException($"the run did not finish within {MaxFramesToEnd} frames");
            game.RunOneFrame();
        }
    }

    /// <summary>Live or tune run: draws a fixed number of frames, then stops.</summary>
    public void RunFrames(int frames, string? shotPrefix = null)
    {
        using var game = NewGame(shotPrefix);
        game.RunOneFrame();
        for (int frame = 1; frame < frames; frame++) game.RunOneFrame();
    }

    /// <summary>A live run of one frame, then whether the running game had released its atlas before and after it was disposed on its own, the device still alive.</summary>
    public (bool Before, bool After) AtlasReleasedAroundDisposeAfterOneFrame()
    {
        using var game = NewGame(shotPrefix: null);
        game.RunOneFrame();
        bool before = game.Running.IsAtlasReleased;
        game.Running.Dispose();
        return (before, game.Running.IsAtlasReleased);
    }

    /// <summary>A live run of one frame, then the presentation parameters the device was made with.</summary>
    public PresentationParameters PresentationAfterOneFrame()
    {
        using var game = NewGame(shotPrefix: null);
        game.RunOneFrame();
        return game.GraphicsDevice.PresentationParameters.Clone();
    }

    GameShell NewGame(string? shotPrefix, bool debugPasses = false) =>
        new(DisplaySettingsFor(shotPrefix), CameraSettingsFor(shotPrefix), ModeFor(shotPrefix, debugPasses), FileSystem, new EmbeddedLevelFiles());

    /// <summary>The display the desktop launcher would choose from the current <see cref="Options"/>.</summary>
    static DisplaySettings DisplaySettingsFor(string? shotPrefix) => DisplaySettingsFactory.Create(Options.InternalHeight, shotPrefix != null, Options.WindowSize);

    static RunMode ModeFor(string? shotPrefix, bool debugPasses) => RunModeFactory.FromOptions(ScreenshotSettingsFactory.FromOptions(shotPrefix, debugPasses));

    static CameraSettings CameraSettingsFor(string? shotPrefix) => CameraSettingsFactory.FromOptions(shotPrefix != null);

    public void Dispose()
    {
        _options.Dispose();
        Console.SetOut(_console);
    }
}
