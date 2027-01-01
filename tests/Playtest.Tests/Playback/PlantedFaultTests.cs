using Game.Core.Balancing;
using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client.Input;
using Game.Client.Maps;
using Game.Client.Rendering.Overlay;
using Game.Client.Runs;
using Game.Client.Tests.Support;
using Playtest.Tests.Support;
using Game.Core.Combat;
using Game.Core.Entities;
using Playtest.Recording;
using Playtest.Session;
using Playtest.Gates;
using Playtest.Playback;
using Xunit;

using Playtest.Tests.Ai;

namespace Playtest.Tests.Playback;

/// <summary>The real game on a private display, played back with faults planted in it: each detector must catch its own, and stay quiet on a sound run.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class PlantedFaultTests
{
    const string Out = "/runs";
    const string DarkTuning = "amb_r=0,amb_g=0,amb_b=0,torch_mul=0,torches_on=0";
    const float ShakePx = 3f;

    readonly MockFileSystem _fileSystem = new();

    public PlantedFaultTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen

    HeldGame NewGame(string? map, string? tuneSet = null) => NewGame(new GameRequest(map), tuneSet);

    HeldGame NewGame(GameRequest request, string? tuneSet = null) => new(request, _fileSystem, new EmbeddedLevelFiles(), tuneSet);

    int Command(Func<GameRequest, IHeldGame> newGame, params string[] args) =>
        new PlaytestCommand(_fileSystem, TimeProvider.System, newGame, NoModel.Make, NoPlayableGame.Make).Run(args, TextReader.Null, new StringWriter());

    /// <summary>A run of the scripted player on <paramref name="map"/>; returns its folder.</summary>
    string Scripted(string map, int turns = 60)
    {
        Command(name => NewGame(name), "scripted", "--map", map, "--max-turns", turns.ToString(), "--out", Out);
        return _fileSystem.Directory.GetDirectories(Out).Single();
    }

    /// <summary>A run in which the hero walks, picks the fireball and casts it; returns its folder.</summary>
    string Casting()
    {
        var folder = RunFolder.Create(_fileSystem, Out, TimeProvider.System);
        var previous = Console.Out;
        using var gameLog = _fileSystem.File.CreateText(folder.GameLogPath);
        Console.SetOut(gameLog);
        using var game = NewGame(TestMaps.ProvingHall);
        using var log = new RunLog(_fileSystem, folder.LogPath);
        var session = new PlaySession(game, log, Referee.Standard(game.Identity.Density), folder, delayTicks: 8, hashIntervalTicks: 30);
        var picture = session.Start().Picture;
        var fire = HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), picture.Width, picture.Height, game.Identity.Density, 0);
        session.Play(new PlayerInput.Pointer(ScriptAction.Tap, fire.CenterX, fire.CenterY));
        var enemy = game.Facts.Things.First(thing => thing.Kind == EntityKind.Banshee);
        // A fireball is aimed by holding and cast on letting go; a tap would only walk there.
        session.Play(new PlayerInput.Pointer(ScriptAction.Down, (int)enemy.ScreenX, (int)enemy.ScreenY));
        session.Play(new PlayerInput.Wait(20));
        session.Play(new PlayerInput.Pointer(ScriptAction.Up, (int)enemy.ScreenX, (int)enemy.ScreenY));
        session.Play(new PlayerInput.Wait(60));
        session.End();
        Console.SetOut(previous);
        return folder.Path;
    }

    /// <summary>Plays the run back with a fault planted between the game and the detectors; returns the faults found.</summary>
    string[] FaultsOf(string folder, Func<HeldGame, IHeldGame> plant, string? tuneSet = null)
    {
        Command(map => plant(NewGame(map, tuneSet)), "playback", folder);
        string report = _fileSystem.File.ReadAllText(_fileSystem.Path.Combine(folder, RunFolder.PlaybackReportName));
        using var json = System.Text.Json.JsonDocument.Parse(report);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, json.RootElement.GetProperty("replay").GetProperty("firstDifferentTick").ValueKind);
        return json.RootElement.GetProperty("findings").EnumerateArray().Select(finding => finding.GetProperty("finding").GetProperty("fault").GetString()!).Distinct().ToArray();
    }

    /// <summary>
    /// Breaks if a detector reports a sound game, or if playing back with frames between the ticks picks other things than the run did:
    /// this map and length are what first showed that.
    /// </summary>
    [Fact]
    public void ASoundFightPlaysBackTheSameWithNothingFound()
    {
        string folder = Scripted("dungeon-20.tmj", turns: 50);

        Assert.Empty(FaultsOf(folder, game => game));
        Assert.NotEmpty(_fileSystem.Directory.GetFiles(_fileSystem.Path.Combine(folder, RunFolder.ClipsName)));
    }

    /// <summary>Breaks if a second playback leaves the first one's strips among its own.</summary>
    [Fact]
    public void APlaybackClearsTheStripsOfTheOneBefore()
    {
        string folder = Scripted(TestMaps.ProvingHall, turns: 4);
        string stale = _fileSystem.Path.Combine(folder, RunFolder.ClipsName, "finding-009-old.png");
        _fileSystem.AddFile(stale, new MockFileData("old"));

        FaultsOf(folder, game => game);

        Assert.False(_fileSystem.File.Exists(stale));
    }

    /// <summary>Breaks if a sound fireball is reported.</summary>
    [Fact]
    public void ASoundCastPlaysBackWithNothingFound()
    {
        Assert.Empty(FaultsOf(Casting(), game => game));
    }

    /// <summary>
    /// Breaks if a scene drawn black goes unnoticed. On the reference map: the tuning darkens ambient and torches only, so a map with an
    /// enemy that throws fire is lit by it.
    /// </summary>
    [Fact]
    public void ABlackSceneIsFound()
    {
        string folder = Scripted(Rooms.ScreenshotMap, turns: 4);

        Assert.Contains(PictureDetector.Blank, FaultsOf(folder, game => game, DarkTuning));
    }

    /// <summary>Breaks if the game drawn without smoothing between ticks goes unnoticed.</summary>
    [Fact]
    public void NoSmoothingBetweenTicksIsStutter()
    {
        string folder = Scripted(Rooms.ScreenshotMap);

        Assert.Contains(MotionDetector.Stutter, FaultsOf(folder, game => new Faulty(game, step => step with { Alpha = 0f })));
    }

    /// <summary>Breaks if a camera that shakes goes unnoticed.</summary>
    [Fact]
    public void AShakingCameraIsFound()
    {
        string folder = Scripted(TestMaps.ProvingHall, turns: 4);
        int frame = 0;

        var faults = FaultsOf(folder, game => new Faulty(game, drawn: drawn => drawn with { CameraX = drawn.CameraX + frame++ % 2 * ShakePx }));

        Assert.Contains(MotionDetector.CameraShake, faults);
    }

    /// <summary>Breaks if a skipped animation frame goes unnoticed.</summary>
    [Fact]
    public void ASkippedAnimationFrameIsFound()
    {
        string folder = Scripted(TestMaps.ProvingHall, turns: 4);
        var faults = FaultsOf(folder, game => new Faulty(game, drawn: drawn => drawn with
        {
            // From the tenth tick on, the hero's animation is one frame further along.
            Characters = drawn.Characters.Select(character => character.Kind == EntityKind.Hero && drawn.Tick >= 10
                ? character with { Frame = (character.Frame + 1) % character.FrameCount }
                : character).ToArray(),
        }));

        Assert.Contains(AnimationDetector.Skipped, faults);
    }

    /// <summary>Breaks if the sword swung during a cast, a fault the game once had, goes unnoticed.</summary>
    [Fact]
    public void ASwordSwingDuringACastIsFound()
    {
        string folder = Casting();
        Assert.Contains("FireballLaunched", _fileSystem.File.ReadAllText(_fileSystem.Path.Combine(folder, RunFolder.GameLogName)));

        var faults = FaultsOf(folder, game => new Faulty(game, drawn: drawn => drawn with
        {
            Characters = drawn.Characters.Select(character => character.Kind == EntityKind.Hero && character.Animation == "cast"
                ? character with { Animation = "attack" }
                : character).ToArray(),
        }));

        Assert.Contains(AnimationDetector.NoCause, faults);
    }

    /// <summary>Breaks if a ghost that is alive but drawn nowhere goes unnoticed.</summary>
    [Fact]
    public void AnInvisibleGhostStopsTheRun()
    {
        Command(name =>
        {
            var game = NewGame(name);
            // The ghost nearest the middle of the screen: the map has more than one, and this one is surely on it.
            game.Frame(new HeldStep(Look: true));
            var (middleX, middleY) = (game.Picture.Width / 2f, game.Picture.Height / 2f);
            int ghost = game.Facts.Things.Where(thing => thing.Kind == EntityKind.Banshee)
                .MinBy(thing => MathF.Abs(thing.ScreenX - middleX) + MathF.Abs(thing.ScreenY - middleY)).Id;
            // Every frame that would draw the whole scene leaves the ghost out.
            return new Faulty(game, step => step.Omit == null ? step with { Omit = ghost } : step);
        }, "scripted", "--map", TestMaps.ProvingHall, "--out", Out);

        string folder = _fileSystem.Directory.GetDirectories(Out).Single();
        var record = RunRecord.Read(_fileSystem, _fileSystem.Path.Combine(folder, RunFolder.LogName));
        Assert.Equal(StateVisibleGate.Name, record.Stopped?.Gate);
        Assert.Contains(StateVisibleGate.Name, _fileSystem.File.ReadAllText(_fileSystem.Path.Combine(folder, RunFolder.ReportName)));
    }

    /// <summary>Breaks if a sound game's ghost is taken for unseen, or its report is not written.</summary>
    [Fact]
    public void ASoundRunPassesEveryGateAndIsReported()
    {
        string folder = Scripted(TestMaps.ProvingHall, turns: 20);

        Assert.Null(RunRecord.Read(_fileSystem, _fileSystem.Path.Combine(folder, RunFolder.LogName)).Stopped);
        FaultsOf(folder, game => game);
        string report = _fileSystem.File.ReadAllText(_fileSystem.Path.Combine(folder, RunFolder.ReportName));
        Assert.Contains("mapHash=", report);
        Assert.Contains("the replay matched", report);
    }

    /// <summary>The real game with a fault put into what it is told to draw, or into what it says it drew.</summary>
    sealed class Faulty(HeldGame game, Func<HeldStep, HeldStep>? step = null, Func<DrawnFrame, DrawnFrame>? drawn = null) : IHeldGame, IDisposable
    {
        DrawnFrame? _drawn;

        public void Frame(HeldStep asked)
        {
            game.Frame(step == null ? asked : step(asked));
            if (asked.Look) _drawn = drawn == null ? game.Drawn : drawn(game.Drawn);
        }

        public HeldFacts Facts => game.Facts;
        public HeldPicture Picture => game.Picture;
        public DrawnFrame Drawn => _drawn ?? throw new InvalidOperationException("no frame has been looked at yet");
        public RunIdentity Identity => game.Identity;
        public string RanOn => game.RanOn;
        public Balance Balance => game.Balance;
        public void SavePicture(string path, HeldPicture picture) => game.SavePicture(path, picture);
        public void Dispose() => game.Dispose();
    }
}
