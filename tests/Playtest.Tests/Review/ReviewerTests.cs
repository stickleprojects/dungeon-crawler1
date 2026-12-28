using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client;
using Playtest.Recording;
using Playtest.Ai;
using Playtest.Playback;
using Playtest.Review;
using Playtest.Tests.Ai;
using Xunit;

namespace Playtest.Tests.Review;

public class ReviewerTests
{
    const string Folder = "/runs/one", FindingClip = "finding-001-jump.png", SampleClip = "sample-1.png", Model = "sonnet";
    const string Meant = "t=19 FireballLaunched Hero 7";
    const string Fine = """{"verdict":"fine","note":"a knight walking"}""";
    const string Fault = """Here: {"verdict":"Fault","note":"the sword is swung"}""";

    readonly MockFileSystem _fileSystem = new();
    static readonly PlaybackResult Played = new(new ReplayResult(null, 2, 50), 100,
        [new ReportedFinding(new Finding("motion", "jump", 40, 20, 4, "moved too far"), 3, [Meant], FindingClip)],
        [new Sample(SampleClip, 1, 0, [])]);

    public ReviewerTests()
    {
        foreach (string clip in new[] { FindingClip, SampleClip }) _fileSystem.AddFile(_fileSystem.Path.Combine(Folder, RunFolder.ClipsName, clip), new MockFileData(clip));
    }

    ReviewRun Review(FakeModel model, double maxCostUsd = 1) => new Reviewer(model, Model, _fileSystem, Folder, maxCostUsd).Review(Played);

    /// <summary>Breaks if a strip is judged without what was meant to happen or which frame was flagged.</summary>
    [Fact]
    public void AFindingIsSentWithItsStripAndWhatWasMeant()
    {
        var model = new FakeModel(Fine);

        Review(model);

        var (_, text, pictures) = model.Asks[0];
        Assert.Equal(_fileSystem.File.ReadAllBytes(_fileSystem.Path.Combine(Folder, RunFolder.ClipsName, FindingClip)), Assert.Single(pictures));
        Assert.Contains(Meant, text);
        Assert.Contains($"Frame {ClipRecorder.FramesBefore + 1} of the picture is at tick 20", text);
        Assert.Contains($"flagged frame {ClipRecorder.FramesBefore + 1}: motion jump: moved too far", text);
    }

    /// <summary>Breaks if samples, where the detectors saw nothing, are not looked at too.</summary>
    [Fact]
    public void SamplesAreJudgedAfterTheFindings()
    {
        var model = new FakeModel(Fault, Fine);

        var review = Review(model);

        Assert.Equal([new ClipVerdict(FindingClip, Verdict.Fault, "the sword is swung"), new ClipVerdict(SampleClip, Verdict.Fine, "a knight walking")], review.Verdicts);
        Assert.Contains("nothing happened", model.Asks[1].Text);
        Assert.Equal(Reviewer.DoneEnd, review.Ended);
    }

    /// <summary>Breaks if the cost limit does not stop the asks.</summary>
    [Fact]
    public void TheCostLimitEndsTheReview()
    {
        var model = new FakeModel(Fine);

        var review = Review(model, maxCostUsd: model.CostUsd);

        Assert.Equal((1, Reviewer.CostEnd), (model.Asks.Count, review.Ended));
    }

    /// <summary>Breaks if an answer that is no verdict is taken as one, or asked again for ever.</summary>
    [Theory]
    [InlineData("no idea")]
    [InlineData("""{"verdict":"1"}""")]
    [InlineData("""{"note":"fine"}""")]
    public void AnUnusableAnswerIsAskedAgainOnlySoOften(string answer)
    {
        var model = new FakeModel(answer);

        var review = Review(model);

        Assert.Equal(Reviewer.MaxAsksPerClip, model.Asks.Count);
        Assert.StartsWith(Reviewer.ReplyEnd, review.Ended);
        Assert.Empty(review.Verdicts);
        Assert.All(review.Asks, ask => Assert.NotNull(ask.Refused));
    }

    /// <summary>Breaks if a model that cannot be asked passes for a finished review.</summary>
    [Fact]
    public void AFailedModelEndsTheReview()
    {
        var review = Review(new FakeModel(Fine) { Failure = "no login" });

        Assert.Equal($"{Reviewer.ModelEnd}: no login", review.Ended);
    }

    [Fact]
    public void AMissingStripThrowsNamingIt()
    {
        _fileSystem.File.Delete(_fileSystem.Path.Combine(Folder, RunFolder.ClipsName, FindingClip));

        var error = Assert.Throws<InputFormatException>(() => Review(new FakeModel(Fine)));

        Assert.Equal(FindingClip, error.Property);
    }
}
