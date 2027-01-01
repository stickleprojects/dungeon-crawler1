using System;
using System.Collections.Generic;
using System.Linq;
using Game.Bots;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Text.Json;
using Game.Client;
using Game.Client.Tests.Support;
using Playtest.Journey;
using Playtest.Session;
using Playtest.Tests.Ai;
using Playtest.Tests.Support;
using Xunit;

namespace Playtest.Tests.Journey;

/// <summary>The one command that runs a journey.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class JourneyCommandTests
{
    const string Out = "/runs";

    readonly MockFileSystem _fileSystem = new();

    public JourneyCommandTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen

    /// <summary>Breaks if a broken journey passes, if the output does not name the failed step, or if its record is not kept.</summary>
    [Fact]
    public void ABrokenJourneyFailsNamingTheStep()
    {
        var output = new StringWriter();
        var command = new PlaytestCommand(_fileSystem, TimeProvider.System, _ => new FakeGame(), NoModel.Make,
            OpenSwallowingGame);

        int exit = command.Run(["journey", "new-game", "--out", Out, "--seed", "5"], TextReader.Null, output);

        var line = JsonDocument.Parse(output.ToString().Trim()).RootElement;
        var record = JsonDocument.Parse(_fileSystem.File.ReadAllText(_fileSystem.Path.Combine(line.GetProperty("folder").GetString()!, "journey.json"))).RootElement;
        Assert.Equal(PlaytestCommand.Failed, exit);
        Assert.False(line.GetProperty("passed").GetBoolean());
        Assert.Equal(JourneyRun.PickSaveSlotOne, line.GetProperty("failedStep").GetString());
        Assert.Equal(5ul, line.GetProperty("seed").GetUInt64());
        var settings = record.GetProperty("settings");
        var expert = BotSettings.For(BotKind.Expert);
        Assert.Equal(5ul, record.GetProperty("seed").GetUInt64());
        Assert.Equal((expert.ReactionTicks, expert.DodgePercent, expert.FireballAccuracyPercent),
            (settings.GetProperty("reactionTicks").GetInt32(), settings.GetProperty("dodgePercent").GetInt32(), settings.GetProperty("fireballAccuracyPercent").GetInt32()));
    }

    IPlayableGame OpenSwallowingGame(ulong seed, string saveFolder, IReadOnlyList<string> mapFileNames) => new PointerSwallowingGame(
        HeldGame.CreateFromStartScreen(seed, saveFolder, _fileSystem, new JourneyLevelFiles(new EmbeddedLevelFiles(), mapFileNames)));

    /// <summary>Breaks if the one command leaves a journey out, stops at the first failure or gives them one result between them.</summary>
    [Fact]
    public void AllRunsEveryJourneyWithItsOwnResult()
    {
        var output = new StringWriter();
        var command = new PlaytestCommand(_fileSystem, TimeProvider.System, _ => new FakeGame(), NoModel.Make, OpenSwallowingGame);

        int exit = command.Run(["journey", "all", "--out", Out], TextReader.Null, output);

        var lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line).RootElement).ToList();
        Assert.Equal(PlaytestCommand.Failed, exit);
        Assert.Equal(["new-game", "die-and-retry", "continue", "potion-chest", "attacks"], lines.Select(line => line.GetProperty("journey").GetString()));
        Assert.All(lines, line => Assert.False(line.GetProperty("passed").GetBoolean()));
    }

    /// <summary>Breaks if a journey that does not exist is run as another one, or silently does nothing.</summary>
    [Theory]
    [InlineData("journey")]
    [InlineData("journey", "old-game")]
    public void AnUnknownJourneyIsRefused(params string[] args)
    {
        var error = Assert.Throws<InputFormatException>(() => ToolArguments.Parse(args));

        Assert.Equal("journey", error.Property);
    }
}
