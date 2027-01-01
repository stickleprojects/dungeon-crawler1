using System;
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
            (seed, saveFolder) => new PointerSwallowingGame(HeldGame.CreateFromStartScreen(seed, saveFolder, _fileSystem, new EmbeddedLevelFiles())));

        int exit = command.Run(["journey", "new-game", "--out", Out, "--seed", "5"], TextReader.Null, output);

        var line = JsonDocument.Parse(output.ToString().Trim()).RootElement;
        Assert.Equal(PlaytestCommand.Failed, exit);
        Assert.False(line.GetProperty("passed").GetBoolean());
        Assert.Equal(NewGameJourney.PickSaveSlotOne, line.GetProperty("failedStep").GetString());
        Assert.Equal(5ul, line.GetProperty("seed").GetUInt64());
        Assert.True(_fileSystem.File.Exists(_fileSystem.Path.Combine(line.GetProperty("folder").GetString()!, "journey.json")));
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
