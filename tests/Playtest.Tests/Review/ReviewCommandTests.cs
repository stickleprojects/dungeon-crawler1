using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Text.Json;
using Game.Client;
using Game.Client.Tests.Support;
using Playtest.Tests.Support;
using Playtest.Recording;
using Playtest.Playback;
using Playtest.Review;
using Playtest.Tests.Ai;
using Xunit;

namespace Playtest.Tests.Review;

/// <summary>
/// The <c>review</c> command on a run of a fake game, played and played back, with a fake model. With the real-game tests, because
/// the commands redirect the console, which they share.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ReviewCommandTests
{
    const string Fine = """{"verdict":"fine","note":"all well"}""";

    readonly MockFileSystem _fileSystem = new();
    readonly string _folder;

    /// <summary>A run of a few turns; its strips are written by hand, as the fake game saves no pictures.</summary>
    public ReviewCommandTests()
    {
        var (_, done) = Command(new FakeModel("""{"type":"wait","ticks":30}"""), "ai", "--out", "/runs", "--max-turns", "4");
        _folder = done.GetProperty("folder").GetString()!;
    }

    (int Exit, JsonElement Done) Command(FakeModel model, params string[] args)
    {
        var output = new StringWriter();
        var command = new PlaytestCommand(_fileSystem, TimeProvider.System, _ => new FakeGame { Pictures = _fileSystem }, _ => model, NoPlayableGame.Make);
        int exit = command.Run(args, TextReader.Null, output);
        return (exit, JsonDocument.Parse(output.ToString().Trim()).RootElement);
    }

    void PlayBack()
    {
        Command(new FakeModel(Fine), "playback", _folder);
        var playback = PlaybackResult.Read(_fileSystem, Path(RunFolder.PlaybackReportName));
        foreach (var sample in playback.Samples) _fileSystem.AddFile(Path(RunFolder.ClipsName, sample.Clip), new MockFileData([1]));
        foreach (var found in playback.Findings) _fileSystem.AddFile(Path(RunFolder.ClipsName, found.Clip!), new MockFileData([1]));
    }

    string Path(params string[] parts) => _fileSystem.Path.Combine([_folder, .. parts]);

    /// <summary>Breaks if the report leaves out the verdicts, or the review is not kept.</summary>
    [Fact]
    public void TheReportSaysWhatTheReviewerSaw()
    {
        PlayBack();

        var (exit, done) = Command(new FakeModel(Fine), "review", _folder);

        Assert.Equal((PlaytestCommand.Passed, Reviewer.DoneEnd), (exit, done.GetProperty("ended").GetString()));
        Assert.Contains("all well", _fileSystem.File.ReadAllText(Path(RunFolder.ReportName)));
        Assert.True(_fileSystem.File.Exists(Path(RunFolder.ReviewName)));
    }

    /// <summary>Breaks if a fault the reviewer sees still passes.</summary>
    [Fact]
    public void AFaultFailsTheCommand()
    {
        PlayBack();

        var (exit, _) = Command(new FakeModel("""{"verdict":"fault","note":"black"}"""), "review", _folder);

        Assert.Equal(PlaytestCommand.Failed, exit);
    }

    /// <summary>Breaks if the verdicts on an earlier playback's strips survive a new one.</summary>
    [Fact]
    public void PlayingBackAgainDropsTheOldReview()
    {
        PlayBack();
        Command(new FakeModel(Fine), "review", _folder);

        PlayBack();

        Assert.False(_fileSystem.File.Exists(Path(RunFolder.ReviewName)));
    }

    /// <summary>Writes a playback that no real run of the fake game would give.</summary>
    void Write(ReplayResult replay, params ReportedFinding[] findings) =>
        new PlaybackResult(replay, 8, findings, []).Write(_fileSystem, Path(RunFolder.PlaybackReportName));

    /// <summary>Breaks if findings past the strip limit, which nobody looked at, pass.</summary>
    [Fact]
    public void AFindingWithNoStripFailsTheCommand()
    {
        Write(new ReplayResult(null, 2, 50), new ReportedFinding(new Finding("motion", "jump", 4, 2, null, "moved too far"), 1, [], null));

        var (exit, done) = Command(new FakeModel(Fine), "review", _folder);

        Assert.Equal((PlaytestCommand.Failed, 1), (exit, done.GetProperty("withoutStrip").GetInt32()));
    }

    /// <summary>Breaks if a model is paid to look at a game other than the one played.</summary>
    [Fact]
    public void ADivergedReplayIsNotReviewed()
    {
        Write(new ReplayResult(30, 2, 50));
        var model = new FakeModel(Fine);

        var error = Assert.Throws<InputFormatException>(() => Command(model, "review", _folder));

        Assert.Equal((RunFolder.PlaybackReportName, 0), (error.Property, model.Asks.Count));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not json")]
    [InlineData("null")]
    public void ARunWithNoReadablePlaybackThrowsNamingIt(string? content)
    {
        if (content != null) _fileSystem.AddFile(Path(RunFolder.PlaybackReportName), new MockFileData(content));

        var error = Assert.Throws<InputFormatException>(() => Command(new FakeModel(Fine), "review", _folder));

        Assert.Equal(RunFolder.PlaybackReportName, error.Property);
    }
}
