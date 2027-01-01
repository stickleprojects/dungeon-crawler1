using System.Collections.Generic;
using Game.Core.Balancing;
using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Text.Json;
using Game.Client.Tests.Support;
using Playtest.Tests.Support;
using Playtest.Recording;
using Playtest.Session;
using Playtest.Ai;
using Xunit;

namespace Playtest.Tests.Ai;

/// <summary>The <c>ai</c> command on a fake game and a fake model. With the real-game tests, because the command redirects the console, which they share.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class AiCommandTests
{
    const string Out = "/runs";
    const string Wait = """{"type":"wait","ticks":3,"note":"looking"}""";

    readonly MockFileSystem _fileSystem = new();

    (int Exit, JsonElement Done) Run(FakeModel model, params string[] options)
    {
        var output = new StringWriter();
        var command = new PlaytestCommand(_fileSystem, TimeProvider.System, _ => new FakeGame { Pictures = _fileSystem }, _ => model, NoPlayableGame.Make);
        int exit = command.Run(["ai", "--out", Out, .. options], TextReader.Null, output);
        return (exit, JsonDocument.Parse(output.ToString().Trim()).RootElement);
    }

    string Report(JsonElement done) => _fileSystem.File.ReadAllText(_fileSystem.Path.Combine(done.GetProperty("folder").GetString()!, RunFolder.ReportName));

    /// <summary>Breaks if the turn limit does not bound the asks.</summary>
    [Fact]
    public void TheTurnLimitEndsTheRun()
    {
        var model = new FakeModel(Wait);

        var (exit, done) = Run(model, "--max-turns", "3");

        Assert.Equal(3, model.Asks.Count);
        Assert.Equal((PlaytestCommand.Passed, AiPlayer.TurnEnd), (exit, done.GetProperty("ended").GetString()));
    }

    /// <summary>Breaks if the report leaves out which model answered, why the player stopped, what it cost or what it said.</summary>
    [Fact]
    public void TheReportSaysWhatThePlayerDidAndCost()
    {
        var (_, done) = Run(new FakeModel(Wait), "--max-turns", "1");

        string report = Report(done);

        Assert.Contains($"({FakeModel.ModelId}); ended: {AiPlayer.TurnEnd}", report);
        Assert.Contains("$0.0010", report);
        Assert.Contains("turn 0: looking", report);
    }

    /// <summary>Breaks if a player that could not play passes.</summary>
    [Fact]
    public void AFailedModelFailsTheCommand()
    {
        var (exit, _) = Run(new FakeModel(Wait) { Failure = "no login" });

        Assert.Equal(PlaytestCommand.Failed, exit);
    }

    /// <summary>Breaks if a run is not played with the seed and difficulty asked for, or its replay not with those the log holds.</summary>
    [Fact]
    public void TheGameIsAskedForTheSeedAndDifficultyAndAReplayForTheLogged()
    {
        var requests = new List<GameRequest>();
        var command = new PlaytestCommand(_fileSystem, TimeProvider.System, request =>
        {
            requests.Add(request);
            return new FakeGame { Pictures = _fileSystem };
        }, _ => new FakeModel(Wait), NoPlayableGame.Make);
        var output = new StringWriter();
        command.Run(["ai", "--out", Out, "--max-turns", "1", ToolArguments.SeedOption, "42", ToolArguments.DifficultyOption, "hard"], TextReader.Null, output);
        string folder = JsonDocument.Parse(output.ToString().Trim()).RootElement.GetProperty("folder").GetString()!;
        var identity = new FakeGame().Identity;

        command.Run(["replay", folder], TextReader.Null, new StringWriter());

        Assert.Equal([new GameRequest(null, 42, Difficulty.Hard), new GameRequest(identity.Map, identity.Seed, identity.Difficulty, identity.HeroAtStart)], requests);
    }
}
