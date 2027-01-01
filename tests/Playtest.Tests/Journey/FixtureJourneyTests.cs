using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text.Json;
using Game.Client.Tests.Support;
using Playtest.Journey;
using Playtest.Session;
using Playtest.Tests.Support;
using Xunit;

namespace Playtest.Tests.Journey;

/// <summary>The journeys on their own small maps, in the real game on a private display, by touch alone.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class FixtureJourneyTests
{
    const string SaveFolderPath = "/saves";
    const string RecordFolderPath = "/record";

    public FixtureJourneyTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen

    static (JourneyResult Result, MockFileSystem Files) Walk(string word, Func<HeldGame, IPlayableGame>? plantFault = null)
    {
        var fileSystem = new MockFileSystem();
        var journey = Assert.Single(JourneyCommand.ParseJourneys(word));
        IPlayableGame Open()
        {
            var game = HeldGame.CreateFromStartScreen(JourneyCommand.DefaultSeed, SaveFolderPath, fileSystem,
                new JourneyLevelFiles(new EmbeddedLevelFiles(), journey.MapFileNames));
            return plantFault?.Invoke(game) ?? game;
        }
        using var run = new JourneyRun(Open, new StepRecorder(fileSystem, RecordFolderPath));
        return (run.PlayAndReport(journey), fileSystem);
    }

    static StepLogEntry[] ReadStepLog(MockFileSystem fileSystem) => fileSystem.File
        .ReadAllLines(fileSystem.Path.Combine(RecordFolderPath, StepRecorder.LogFileName))
        .Select(line => JsonSerializer.Deserialize<StepLogEntry>(line, new JsonSerializerOptions { PropertyNameCaseInsensitive = true, IncludeFields = true })!)
        .ToArray();

    /// <summary>
    /// Breaks if a step of the journey no longer comes out, the same seed gives other inputs or another end, or a step is left without its
    /// log line or picture.
    /// </summary>
    [Theory]
    [InlineData("die-and-retry")]
    [InlineData("continue")]
    [InlineData("potion-chest")]
    [InlineData("attacks")]
    public void TheJourneyPassesRepeatsAndRecordsEachStep(string word)
    {
        var (first, files) = Walk(word);
        var (second, _) = Walk(word);

        Assert.Null(first.Reason);
        Assert.Equal(first.FrameInputs, second.FrameInputs);
        Assert.Equal(first.FinalStateHash, second.FinalStateHash);
        var steps = ReadStepLog(files);
        Assert.All(steps, step => Assert.True(step.Passed && files.File.Exists(files.Path.Combine(RecordFolderPath, step.Screenshot!))));
        Assert.Equal(first.FrameInputs, steps.SelectMany(step => step.Inputs));
    }

    /// <summary>Breaks if a journey whose touches in the level do nothing passes, or blames another step.</summary>
    [Theory]
    [InlineData("die-and-retry", RetryJourney.Restart)]
    [InlineData("continue", JourneyRun.OpenFireStaffChest)]
    [InlineData("potion-chest", PotionChestJourney.SwordKill)]
    [InlineData("attacks", JourneyRun.OpenFireStaffChest)]
    public void WithTouchesLostInTheLevelTheJourneyFailsAtItsFirstTouch(string word, string step)
    {
        var (result, files) = Walk(word, game => new PointerSwallowingGame(game, onlyInLevels: true));

        Assert.Equal(step, result.FailedStepName);
        var last = ReadStepLog(files)[^1];
        Assert.Equal((step, false), (last.Step, last.Passed));
    }

    /// <summary>Breaks if a picture that cannot be saved hides the step's own failure, or passes a step with no picture.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APictureThatCannotBeSavedFailsAPassedStepAndIsNotedOnAFailedOne(bool stepFails)
    {
        var fileSystem = new MockFileSystem();
        string picture = fileSystem.Path.Combine(RecordFolderPath, StepRecorder.PicturesFolderName, "step-01.png");
        fileSystem.AddFile(picture, new MockFileData("") { Attributes = FileAttributes.ReadOnly });
        using var run = new JourneyRun(() => HeldGame.CreateFromStartScreen(JourneyCommand.DefaultSeed, SaveFolderPath, fileSystem, new EmbeddedLevelFiles()),
            new StepRecorder(fileSystem, RecordFolderPath));

        var error = Assert.Throws<JourneyStepFailedException>(() => run.RunStep("any step", () => JourneyRun.Require(!stepFails, "planted")));

        var entry = Assert.Single(ReadStepLog(fileSystem));
        Assert.Equal((false, error.Reason, (string?)null), (entry.Passed, entry.Reason, entry.Screenshot));
        Assert.Equal(stepFails, error.Reason == "planted");
        Assert.NotNull(entry.ScreenshotError);
    }

    /// <summary>Breaks if a button that is not on the screen is tapped anyway, or passed over.</summary>
    [Fact]
    public void AStartButtonThatIsNotShownFailsTheStep()
    {
        var fileSystem = new MockFileSystem();
        using var run = new JourneyRun(() => HeldGame.CreateFromStartScreen(JourneyCommand.DefaultSeed, SaveFolderPath, fileSystem, new EmbeddedLevelFiles()),
            new StepRecorder(fileSystem, RecordFolderPath));

        var error = Assert.Throws<JourneyStepFailedException>(() =>
            run.RunStep("press CONTINUE", () => run.Actor.AttemptsTo(new TapStartButton(new Game.Client.Menu.ContinueButton()))));

        Assert.Equal("press CONTINUE", error.StepName);
    }
}
