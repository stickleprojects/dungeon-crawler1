using Game.Core.Balancing;
using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text.Json;
using Game.Client.Maps;
using Game.Client.Runs;
using Game.Client.Tests.Support;
using Playtest.Tests.Support;
using Playtest.Recording;
using Playtest.Session;
using Playtest.Gates;
using Playtest.Tests.Ai;
using Xunit;

namespace Playtest.Tests;

/// <summary>The real game on a private display, driven by the scripted player through the whole tool: the fight, its replay and faults planted in it.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class FightTests
{
    const string Out = "/runs";
    const string DarkTuning = "amb_r=0,amb_g=0,amb_b=0,torch_mul=0,torches_on=0";

    readonly MockFileSystem _fileSystem = new();

    public FightTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen

    HeldGame NewGame(string? map, string? tuneSet = null) => NewGame(new GameRequest(map), tuneSet);

    HeldGame NewGame(GameRequest request, string? tuneSet = null) => new(request, _fileSystem, new EmbeddedLevelFiles(), tuneSet);

    (int Exit, JsonElement Reply) Run(Func<GameRequest, IHeldGame> newGame, params string[] args)
    {
        var output = new StringWriter();
        int exit = new PlaytestCommand(_fileSystem, TimeProvider.System, newGame, NoModel.Make, NoPlayableGame.Make).Run(args, TextReader.Null, output);
        return (exit, JsonDocument.Parse(output.ToString().Trim().Split(Environment.NewLine)[^1]).RootElement);
    }

    static string FolderOf(JsonElement done) => done.GetProperty("folder").GetString()!;

    /// <summary>
    /// Breaks if a fight cannot be played through the session, or its replay goes another way. On the reference map: the fights here need
    /// ghosts only, which the scripted player can see and finish; with others on the map the run lasts to its turn limit.
    /// </summary>
    [Fact]
    public void AScriptedFightReplaysWithTheSameStateHashes()
    {
        var (exit, done) = Run(map => NewGame(map), "scripted", "--map", Rooms.ScreenshotMap, "--out", Out);
        string folder = FolderOf(done);
        string gameLog = _fileSystem.File.ReadAllText(_fileSystem.Path.Combine(folder, RunFolder.GameLogName));

        var (replayExit, replay) = Run(map => NewGame(map), "replay", folder);

        Assert.Equal(PlaytestCommand.Passed, exit);
        Assert.Contains("EntityDied", gameLog);
        Assert.Equal(PlaytestCommand.Passed, replayExit);
        Assert.True(replay.GetProperty("match").GetBoolean());
        Assert.True(replay.GetProperty("hashes").GetInt32() > 1);
    }

    /// <summary>Breaks if the replay would match whatever it did: without the first tap the game must differ.</summary>
    [Fact]
    public void AReplayWithoutOneOfItsInputsDoesNotMatch()
    {
        var (_, done) = Run(map => NewGame(map), "scripted", "--map", Rooms.ScreenshotMap, "--out", Out);
        string log = _fileSystem.Path.Combine(FolderOf(done), RunFolder.LogName);
        var lines = _fileSystem.File.ReadAllLines(log).ToList();
        lines.Remove(lines.First(line => line.Contains("\"pointer\"")));
        _fileSystem.File.WriteAllLines(log, lines);

        var (exit, replay) = Run(map => NewGame(map), "replay", FolderOf(done));

        Assert.Equal(PlaytestCommand.Failed, exit);
        Assert.False(replay.GetProperty("match").GetBoolean());
    }

    /// <summary>Breaks if the real game is not held on the seed and difficulty asked for, so a logged run could not be replayed.</summary>
    [Fact]
    public void TheRealGameIsHeldOnTheSeedAndDifficultyAskedFor()
    {
        using var game = NewGame(new GameRequest(TestMaps.ProvingHall, Seed: 42, Difficulty.Hard));

        Assert.Equal((42ul, Difficulty.Hard), (game.Identity.Seed, game.Identity.Difficulty));
    }

    /// <summary>Breaks if a scene drawn black, HUD and all, is driven on.</summary>
    [Fact]
    public void ABlackSceneInTheRealGameStopsTheRun()
    {
        var (exit, done) = Run(map => NewGame(map, DarkTuning), "scripted", "--map", TestMaps.ProvingHall, "--out", Out);

        Assert.Equal(PlaytestCommand.Failed, exit);
        Assert.Equal(ScreenAliveGate.Name, done.GetProperty("stoppedBy").GetString());
    }

    /// <summary>
    /// Breaks if taps that never reach the real game go unnoticed. On the reference map: a hero who cannot move needs a ghost that comes
    /// to him, which another map need not have.
    /// </summary>
    [Fact]
    public void ClicksThatDoNotReachTheRealGameStopTheRun()
    {
        var (_, done) = Run(map => new DeafToClicks(NewGame(map)), "scripted", "--map", Rooms.ScreenshotMap, "--out", Out);

        Assert.Equal(ClicksLandGate.Name, done.GetProperty("stoppedBy").GetString());
    }

    /// <summary>The real game with its pointer cut: the planted "click that does nothing".</summary>
    sealed class DeafToClicks(HeldGame game) : IHeldGame, IDisposable
    {
        public void Frame(HeldStep step) => game.Frame(step with { Pointer = null });
        public HeldFacts Facts => game.Facts;
        public HeldPicture Picture => game.Picture;
        public RunIdentity Identity => game.Identity;
        public string RanOn => game.RanOn;
        public Balance Balance => game.Balance;
        public DrawnFrame Drawn => game.Drawn;
        public void SavePicture(string path, HeldPicture picture) => game.SavePicture(path, picture);
        public void Dispose() => game.Dispose();
    }
}
