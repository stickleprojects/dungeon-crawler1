using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Bots;
using Game.Client.Saves;
using Game.Client.Tests.Support;
using Playtest.Journey;
using Playtest.Session;
using Playtest.Tests.Support;
using Xunit;

namespace Playtest.Tests.Journey;

/// <summary>The real game on a private display, from its start screen to its second level, by touch alone.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class NewGameJourneyTests
{
    const string SaveFolderPath = "/saves";

    readonly MockFileSystem _fileSystem = new();

    public NewGameJourneyTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen

    HeldGame StartNewGame(MockFileSystem fileSystem) => HeldGame.CreateFromStartScreen(JourneyCommand.DefaultSeed, SaveFolderPath, fileSystem, new EmbeddedLevelFiles());

    (JourneyResult Result, string? Save) RunJourney()
    {
        var fileSystem = new MockFileSystem();
        using var game = StartNewGame(fileSystem);
        var result = new NewGameJourney(game, BotSettings.For(BotKind.Expert)).PlayAndReport();
        string save = fileSystem.Path.Combine(SaveFolderPath, FileSaveSlotTextStore.FileNameFor(1));
        return (result, fileSystem.File.Exists(save) ? fileSystem.File.ReadAllText(save) : null);
    }

    /// <summary>
    /// Breaks if the bot cannot win level 1 by touch, the hero's state is not carried to the next level, the win is not saved in the
    /// slot picked, or the same seed gives other inputs or another end. One test, as each run plays a whole level.
    /// </summary>
    [Fact]
    public void TheJourneyPassesAndRepeatsWithTheSameInputsAndEnd()
    {
        var (first, save) = RunJourney();
        var (second, _) = RunJourney();

        Assert.Null(first.Reason);
        Assert.True(first.Succeeded);
        Assert.NotNull(save);
        Assert.NotEmpty(first.FrameInputs);
        Assert.Equal(first.FrameInputs, second.FrameInputs);
        Assert.Equal(first.FinalStateHash, second.FinalStateHash);
    }

    /// <summary>Breaks if a journey whose taps do nothing passes, or blames another step.</summary>
    [Fact]
    public void WithTapsThatNeverReachTheGameTheSlotStepFails()
    {
        using var game = StartNewGame(_fileSystem);

        var result = new NewGameJourney(new PointerSwallowingGame(game), BotSettings.For(BotKind.Expert)).PlayAndReport();

        Assert.False(result.Succeeded);
        Assert.Equal(NewGameJourney.PickSaveSlotOne, result.FailedStepName);
    }

    /// <summary>Breaks if a level the bot does not win in its time is taken for won.</summary>
    [Fact]
    public void ABotOutOfTimeFailsTheWinStep()
    {
        using var game = StartNewGame(_fileSystem);

        var result = new NewGameJourney(game, BotSettings.For(BotKind.Expert), maxTicksToWinLevel: 1).PlayAndReport();

        Assert.Equal(NewGameJourney.WinFirstLevel, result.FailedStepName);
    }
}
