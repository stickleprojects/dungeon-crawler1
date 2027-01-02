using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text.Json;
using Game.Bots;
using Game.Client;
using Game.Client.Tests.Support;
using Playtest.Journey;
using Playtest.Session;
using Playtest.Tests.Ai;
using Playtest.Tests.Support;
using Xunit;

namespace Playtest.Tests.Journey;

/// <summary>
/// The one command that runs a journey. It is run against a <see cref="PointerEventDroppingGame"/> here: every journey fails at its
/// first tap, so no level is played.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class JourneyCommandTests
{
    const string Out = "/runs";

    readonly MockFileSystem _fileSystem = new();

    public JourneyCommandTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen

    (int Exit, JourneyResultLine[] Lines) Run(params string[] args)
    {
        var output = new StringWriter();
        var command = new PlaytestCommand(_fileSystem, TimeProvider.System, _ => new FakeGame(), NoModel.Make, OpenGameIgnoringTouch);
        int exit = command.Run(args, TextReader.Null, output);
        return (exit, output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonSerializer.Deserialize<JourneyResultLine>(line, JourneyCommand.OutputJson)!).ToArray());
    }

    IPlayableGame OpenGameIgnoringTouch(ulong seed, string saveFolder, IReadOnlyList<string> mapFileNames) => new PointerEventDroppingGame(
        HeldGame.CreateFromStartScreen(seed, saveFolder, _fileSystem, new JourneyLevelFiles(new EmbeddedLevelFiles(), mapFileNames)));

    JourneyRunDetail ReadRunDetail(JourneyResultLine line) => JsonSerializer.Deserialize<JourneyRunDetail>(
        _fileSystem.File.ReadAllText(_fileSystem.Path.Combine(line.Folder, JourneyCommand.ResultFileName)), JourneyCommand.OutputJson)!;

    /// <summary>Breaks if a broken journey passes, or the printed line does not name the failed step and the seed asked for.</summary>
    [Fact]
    public void ABrokenJourneyFailsNamingTheStep()
    {
        var (exit, lines) = Run(ToolArguments.JourneyWord, NewGameJourney.CommandLineId, ToolArguments.OutOption, Out, ToolArguments.SeedOption, "5");

        var line = Assert.Single(lines);
        Assert.Equal(PlaytestCommand.Failed, exit);
        Assert.Equal((ToolArguments.JourneyWord, NewGameJourney.CommandLineId, false, JourneyRun.PickSaveSlotOne, 5ul),
            (line.Type, line.Journey, line.Passed, line.FailedStep, line.Seed));
        Assert.NotNull(line.Reason);
    }

    /// <summary>Breaks if a run's record is not kept, or does not say which bot and settings played, on which seed, and how it went.</summary>
    [Fact]
    public void TheRunIsRecordedWithItsSeedAndBotSettings()
    {
        var (_, lines) = Run(ToolArguments.JourneyWord, NewGameJourney.CommandLineId, ToolArguments.OutOption, Out, ToolArguments.SeedOption, "5");

        var detail = ReadRunDetail(Assert.Single(lines));

        Assert.Equal((NewGameJourney.CommandLineId, 5ul, (BotKind?)BotKind.Expert), (detail.Journey, detail.Seed, detail.Bot));
        Assert.Equal(BotSettings.For(BotKind.Expert), detail.Settings);
        Assert.Equal(JourneyRun.PickSaveSlotOne, detail.Result.FailedStepName);
        Assert.NotEmpty(detail.Result.FrameInputs);
    }

    /// <summary>
    /// Breaks if <see cref="JourneyCommand.AllKeyword"/> leaves a journey out, stops at the first failure or gives them one result between
    /// them. A new journey is added here, so that one that is not found shows.
    /// </summary>
    [Fact]
    public void AllRunsEveryJourneyWithItsOwnResult()
    {
        var (exit, lines) = Run(ToolArguments.JourneyWord, JourneyCommand.AllKeyword, ToolArguments.OutOption, Out);

        Assert.Equal(PlaytestCommand.Failed, exit);
        Assert.Equal(
            new[] { AllAttacksJourney.CommandLineId, ContinueJourney.CommandLineId, RetryJourney.CommandLineId, NewGameJourney.CommandLineId, PotionChestJourney.CommandLineId }
                .Order(StringComparer.Ordinal),
            lines.Select(line => line.Journey));
        Assert.All(lines, line => Assert.Equal((false, JourneyRun.PickSaveSlotOne, line.Journey), (line.Passed, line.FailedStep, ReadRunDetail(line).Journey)));
    }

    /// <summary>Breaks if a journey that does not exist is run as another one, or silently does nothing.</summary>
    [Theory]
    [InlineData(ToolArguments.JourneyWord)]
    [InlineData(ToolArguments.JourneyWord, "old-game")]
    public void AnUnknownJourneyIsRefused(params string[] args)
    {
        var error = Assert.Throws<InputFormatException>(() => ToolArguments.Parse(args));

        Assert.Equal(ToolArguments.JourneyWord, error.Property);
    }

    /// <summary>Breaks if a journey cannot be asked for by its id: two share one, or one takes the word for all of them.</summary>
    [Fact]
    public void EveryJourneyHasItsOwnId()
    {
        var ids = JourneyCatalog.All().Select(journey => journey.Id).ToList();

        Assert.Equal(ids.Distinct(), ids);
        Assert.DoesNotContain(JourneyCommand.AllKeyword, ids);
    }
}
