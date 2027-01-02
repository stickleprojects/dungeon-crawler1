using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Bots;
using Game.Client.Saves;
using Game.Core.Balancing;
using Game.Core.Saves;
using Game.Core.Tests.Support;
using Game.Client.Maps;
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
    const string RecordFolderPath = "/record";

    readonly MockFileSystem _fileSystem = new();

    public NewGameJourneyTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen

    HeldGame StartNewGame(MockFileSystem fileSystem) => HeldGame.CreateFromStartScreen(JourneyCommand.DefaultSeed, SaveFolderPath, fileSystem, new EmbeddedLevelFiles());

    static JourneyResult Walk(IJourney journey, Func<IPlayableGame> open, MockFileSystem fileSystem)
    {
        using var run = new JourneyRun(open, new StepRecorder(fileSystem, RecordFolderPath));
        return run.PlayAndReport(journey);
    }

    (JourneyResult Result, string? Save) RunJourney()
    {
        var fileSystem = new MockFileSystem();
        var result = Walk(new NewGameJourney(), () => StartNewGame(fileSystem), fileSystem);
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
        var slot = SaveSlotJson.Parse(save!, TestBalance.Shipped);
        Assert.Equal((LevelListLoader.Read(new EmbeddedLevelFiles()).MapFileNames[1], Difficulty.Easy, JourneyCommand.DefaultSeed),
            (slot.LastLevelMapFile, slot.Difficulty, slot.Seed));
        Assert.NotEmpty(first.FrameInputs);
        Assert.Equal(first.FrameInputs, second.FrameInputs);
        Assert.Equal(first.FinalStateHash, second.FinalStateHash);
    }

    /// <summary>Breaks if a journey whose taps do nothing passes, or blames another step.</summary>
    [Fact]
    public void WithTapsThatNeverReachTheGameTheSlotStepFails()
    {
        var result = Walk(new NewGameJourney(), () => new PointerEventDroppingGame(StartNewGame(_fileSystem)), _fileSystem);

        Assert.False(result.Succeeded);
        Assert.Equal(JourneyRun.PickSaveSlotOne, result.FailedStepName);
    }

    /// <summary>Breaks if a level the bot does not win in its time is taken for won.</summary>
    [Fact]
    public void ABotOutOfTimeFailsTheWinStep()
    {
        var result = Walk(new NewGameJourney(BotKind.Expert, maxTicksToWinLevel: 1), () => StartNewGame(_fileSystem), _fileSystem);

        Assert.Equal(NewGameJourney.WinFirstLevel, result.FailedStepName);
    }
}
