using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client.Audio;
using Game.Client.Cameras;
using Game.Client.Input;
using Game.Client.Launch;
using Game.Client.Menu;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Client.Saves;
using Game.Client.Tests.Support;
using Game.Core;
using Xunit;

namespace Game.Client.Tests.Runs;

/// <summary>A held run played as a player's game: from the start screen, with the driver's pointer as the finger.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class PlayedHeldRunTests : IDisposable
{
    const ulong GameSeed = 77;

    readonly HeldRun _run = new(isPlayed: true);
    readonly GameShell _shell;

    public PlayedHeldRunTests(HeadlessDisplay display)
    {
        ArgumentNullException.ThrowIfNull(display);
        var options = new GameOptions();
        var settings = DisplaySettingsFactory.Create(options.Render.InternalHeightPx, isScreenshot: true, windowOverride: null);
        var camera = CameraSettingsFactory.FromOptions(options.Render, options.Run, isScreenshot: false);
        var devices = new PlayerDevices(() => new SilentSoundOutput(), new MemoryAudioSettingsStore(), new MemorySaveSlotTextStore());
        _shell = new GameShell(settings, camera, _run, options, new SafeArea(), new MockFileSystem(), new EmbeddedLevelFiles(), devices, newGameSeed: () => GameSeed);
        _shell.RunOneFrame();
    }

    public void Dispose()
    {
        using var game = _shell;
        using var release = new TextureRelease(_shell);
    }

    void Frame(HeldStep step)
    {
        _run.Ask(step);
        _shell.RunOneFrame();
    }

    void TapStartScreenButton(StartScreenButton button)
    {
        var place = _run.VisibleStartButtons.Single(shown => shown.Button == button);
        Frame(new HeldStep(Pointer: new HeldPointer(PointerPhase.Down, place.X, place.Y)));
        Frame(new HeldStep(Pointer: new HeldPointer(PointerPhase.Up, place.X, place.Y)));
    }

    void TapThroughToLevelOne()
    {
        TapStartScreenButton(new SaveSlotButton(1));
        TapStartScreenButton(new NewGameButton());
        TapStartScreenButton(new DifficultyButton(Core.Balancing.Difficulty.Easy));
        TapStartScreenButton(new LevelButton(0));
        while (_run.LevelsStarted == 0) _shell.RunOneFrame();
    }

    /// <summary>Breaks if the driver's pointer does not reach the menu, or a new game is not given the seed asked for.</summary>
    [Fact]
    public void TappingThroughTheStartScreenStartsALevelOnTheSeed()
    {
        TapThroughToLevelOne();

        Assert.Equal((1, GameSeed), (_run.LevelsStarted, _run.Seed));
        Assert.Empty(_run.VisibleStartButtons);
    }

    /// <summary>Breaks if a driver cannot see the start screen it is about to tap.</summary>
    [Fact]
    public void ALookAtTheStartScreenKeepsItsPicture()
    {
        Frame(new HeldStep(Look: true));

        var picture = _run.Picture;

        Assert.NotNull(picture);
        Assert.All(_run.VisibleStartButtons, shown => Assert.True(shown.X < picture.Width && shown.Y < picture.Height));
        Assert.True(picture.Pixels.Distinct().Count() > 1);
    }

    /// <summary>Breaks if the world's answer to a pointer's command is not reported, or is reported for a later frame too.</summary>
    [Fact]
    public void ACommandAndItsAnswerAreReportedForItsFrameOnly()
    {
        TapThroughToLevelOne();
        var (x, y) = _run.FloorPointScreenPixel(_run.World.Hero.Pos);

        Frame(new HeldStep(Advance: true, Pointer: new HeldPointer(PointerPhase.Down, x, y)));
        var answered = _run.PointerOutcomes.ToList();
        Frame(new HeldStep(Advance: true));

        Assert.IsType<MoveTo>(Assert.Single(answered).Command);
        Assert.Empty(_run.PointerOutcomes);
    }

    /// <summary>Breaks if the floor reported under a pixel is not the floor drawn there.</summary>
    [Fact]
    public void TheFloorUnderAPointsPixelIsThatPoint()
    {
        TapThroughToLevelOne();
        var hero = _run.World.Hero.Pos;
        var (x, y) = _run.FloorPointScreenPixel(hero);

        var picked = _run.FloorPointAtPixel(x, y);

        Assert.NotNull(picked);
        Assert.True(picked.Value.GroundDistanceTo(hero) < 0.2f);
    }
}
