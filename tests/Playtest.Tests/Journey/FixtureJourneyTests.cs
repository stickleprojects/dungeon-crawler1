using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text.Json;
using Game.Client.Maps;
using Game.Client.Menu;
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
    const string PlaceholderStepName = "any step";
    const string ExpectedFailureReason = "planted";

    static readonly JsonSerializerOptions LogJson = new() { PropertyNameCaseInsensitive = true, IncludeFields = true };

    public FixtureJourneyTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen

    /// <summary>The ids of the journeys that have their own maps.</summary>
    public static TheoryData<string> JourneysOnTheirOwnMaps() =>
        new(JourneyCatalog.All().Where(journey => journey.MapFileNames.Count > 0).Select(journey => journey.Id));

    static (JourneyResult Result, MockFileSystem Files) Walk(string journeyId, Func<HeldGame, IPlayableGame>? plantFault = null,
        Func<ILevelFiles, ILevelFiles>? plantMapFault = null)
    {
        var fileSystem = new MockFileSystem();
        var journey = Assert.Single(JourneyCommand.ParseJourneys(journeyId));
        IPlayableGame Open()
        {
            ILevelFiles levels = new JourneyLevelFiles(new EmbeddedLevelFiles(), journey.MapFileNames);
            var game = HeldGame.CreateFromStartScreen(JourneyCommand.DefaultSeed, SaveFolderPath, fileSystem, plantMapFault?.Invoke(levels) ?? levels);
            return plantFault?.Invoke(game) ?? game;
        }
        using var run = new JourneyRun(Open, new StepRecorder(fileSystem, RecordFolderPath));
        return (run.PlayAndReport(journey), fileSystem);
    }

    static StepLogEntry[] ReadStepLog(MockFileSystem fileSystem) => fileSystem.File
        .ReadAllLines(fileSystem.Path.Combine(RecordFolderPath, StepRecorder.LogFileName))
        .Select(line => JsonSerializer.Deserialize<StepLogEntry>(line, LogJson)!)
        .ToArray();

    static JourneyRun OpenRun(MockFileSystem fileSystem) => new(
        () => HeldGame.CreateFromStartScreen(JourneyCommand.DefaultSeed, SaveFolderPath, fileSystem, new EmbeddedLevelFiles()),
        new StepRecorder(fileSystem, RecordFolderPath));

    /// <summary>
    /// Breaks if a step of the journey no longer comes out, the same seed gives other inputs or another end, or a step is left without its
    /// log line or picture.
    /// </summary>
    [Theory]
    [MemberData(nameof(JourneysOnTheirOwnMaps))]
    public void TheJourneyPassesRepeatsAndRecordsEachStep(string journeyId)
    {
        var (first, files) = Walk(journeyId);
        var (second, _) = Walk(journeyId);

        Assert.Null(first.Reason);
        Assert.Equal(first.FrameInputs, second.FrameInputs);
        Assert.Equal(first.FinalStateHash, second.FinalStateHash);
        var steps = ReadStepLog(files);
        Assert.NotEmpty(steps);
        Assert.All(steps, step => Assert.True(step.Passed && files.File.Exists(files.Path.Combine(RecordFolderPath, step.Screenshot!))));
        Assert.Equal(first.FrameInputs, steps.SelectMany(step => step.Inputs));
    }

    /// <summary>Breaks if a journey whose touches in the level do nothing passes, or blames another step.</summary>
    [Theory]
    [InlineData(RetryJourney.CommandLineId, RetryJourney.Restart)]
    [InlineData(ContinueJourney.CommandLineId, JourneyRun.OpenFireStaffChest)]
    [InlineData(PotionChestJourney.CommandLineId, PotionChestJourney.SwordKill)]
    [InlineData(AllAttacksJourney.CommandLineId, JourneyRun.OpenFireStaffChest)]
    public void WithTouchesLostInTheLevelTheJourneyFailsAtItsFirstTouch(string journeyId, string step)
    {
        var (result, files) = Walk(journeyId, game => new PointerEventDroppingGame(game, onlyInLevels: true));

        Assert.Equal(step, result.FailedStepName);
        var last = ReadStepLog(files)[^1];
        Assert.Equal((step, false), (last.Step, last.Passed));
    }

    /// <summary>Breaks if a chest that gives something else is taken for the potion chest, or the failure blames a potion left lying.</summary>
    [Fact]
    public void AChestThatDropsNoPotionFailsAtItsOpening()
    {
        const string plainChest = """
            "type": "chest", "x": 35.0, "y": 55.0
            """;
        const string instantCastChest = """
            "type": "chest", "x": 35.0, "y": 55.0, "properties": [{"name": "gives", "type": "string", "value": "instant_cast"}]
            """;

        var (result, _) = Walk(PotionChestJourney.CommandLineId,
            plantMapFault: levels => new FaultInjectingLevelFiles(levels, new PotionChestJourney().MapFileNames[0], plainChest, instantCastChest));

        Assert.Equal((PotionChestJourney.OpenPotionChest, PotionChestJourney.NoPotionReason), (result.FailedStepName, result.Reason));
    }

    /// <summary>Breaks if a hero who dies with no monster on the map, or never dies, passes for one the monsters killed.</summary>
    [Fact]
    public void WithNoMonsterThereTheHeroIsNotSaidToBeKilled()
    {
        var (result, _) = Walk(RetryJourney.CommandLineId,
            plantMapFault: levels => new FaultInjectingLevelFiles(levels, new RetryJourney().MapFileNames[0], "\"type\": \"hollow_warden\"", "\"type\": \"torch\""));

        Assert.Equal(RetryJourney.LetMonstersKillHero, result.FailedStepName);
    }

    /// <summary>Breaks if a step that did what it must passes although its picture was not saved.</summary>
    [Fact]
    public void APassedStepWhosePictureCannotBeSavedFails()
    {
        var fileSystem = FileSystemWithUnwritableFirstPicture();
        using var run = OpenRun(fileSystem);

        var error = Assert.Throws<JourneyStepFailedException>(() => run.RunStep(PlaceholderStepName, () => { }));

        var entry = Assert.Single(ReadStepLog(fileSystem));
        Assert.Equal((false, (string?)null, entry.ScreenshotError), (entry.Passed, entry.Screenshot, error.Reason));
    }

    /// <summary>Breaks if a picture that cannot be saved hides why a step failed.</summary>
    [Fact]
    public void AFailedStepKeepsItsOwnReasonWhenItsPictureCannotBeSaved()
    {
        var fileSystem = FileSystemWithUnwritableFirstPicture();
        using var run = OpenRun(fileSystem);

        var error = Assert.Throws<JourneyStepFailedException>(() => run.RunStep(PlaceholderStepName, () => JourneyRun.Require(false, ExpectedFailureReason)));

        var entry = Assert.Single(ReadStepLog(fileSystem));
        Assert.Equal((ExpectedFailureReason, ExpectedFailureReason), (error.Reason, entry.Reason));
        Assert.NotNull(entry.ScreenshotError);
    }

    static MockFileSystem FileSystemWithUnwritableFirstPicture()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(fileSystem.Path.Combine(RecordFolderPath, StepRecorder.RelativeScreenshotPath(1)), new MockFileData("") { Attributes = FileAttributes.ReadOnly });
        return fileSystem;
    }

    /// <summary>Breaks if a button that is not on the screen is tapped anyway, or passed over.</summary>
    [Fact]
    public void AStartButtonThatIsNotShownFailsTheStep()
    {
        using var run = OpenRun(new MockFileSystem());

        var error = Assert.Throws<JourneyStepFailedException>(() =>
            run.RunStep(ContinueJourney.PressContinue, () => run.Actor.AttemptsTo(new TapStartButton(new ContinueButton()))));

        Assert.Equal(ContinueJourney.PressContinue, error.StepName);
        Assert.Empty(run.Game.FrameInputs);
    }

    /// <summary>A fault planted on purpose: the files as they are, but with one piece of text replaced in one of them.</summary>
    sealed class FaultInjectingLevelFiles(ILevelFiles files, string faultyFileName, string text, string replacement) : ILevelFiles
    {
        public string ReadText(string name)
        {
            string content = files.ReadText(name);
            if (name != faultyFileName) return content;
            Assert.Contains(text, content);
            return content.Replace(text, replacement);
        }
    }
}
