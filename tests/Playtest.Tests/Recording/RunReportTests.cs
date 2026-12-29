using Game.Core.Balancing;
using System.Collections.Generic;
using Game.Client.Runs;
using Playtest.Recording;
using Playtest.Session;
using Playtest.Playback;
using Playtest.Review;
using Xunit;

namespace Playtest.Tests.Recording;

public class RunReportTests
{
    const string Commit = "abc123", RanOn = "map=a.tmj lights=2 enemies=3", Clip = "finding-001-jump.png", SampleClip = "sample-1.png";

    static RunRecord Record(LogEntry.Stopped? stopped = null, LogEntry.Cleared? cleared = null) => new(
        new LogEntry.Header(new RunIdentity("a.tmj", 2, 7, 100, 80, 176, 1f, Commit, 3, Difficulty.Easy, "hero"), 8, 30, RanOn),
        new Dictionary<int, HeldStep>(), new Dictionary<int, ulong>(), 50, stopped, cleared);

    static PlaybackResult Played(int? firstDifferentTick = null, params ReportedFinding[] findings) =>
        new(new ReplayResult(firstDifferentTick, 2, 50), 100, findings, [new Sample(SampleClip, 30, 15, [])]);

    /// <summary>Breaks if a report does not say what it ran on: results could then be confused.</summary>
    [Fact]
    public void ItSaysWhatItRanOn()
    {
        string report = RunReport.Of(Record(), playback: null);

        Assert.Contains(Commit, report);
        Assert.Contains(RanOn, report);
    }

    /// <summary>Breaks if the gate that stopped a run, and why, is left out.</summary>
    [Fact]
    public void ItSaysWhichGateStoppedTheRun()
    {
        string report = RunReport.Of(Record(new LogEntry.Stopped(40, "stateVisible", "Banshee 4 unseen")), playback: null);

        Assert.Contains("stateVisible", report);
        Assert.Contains("Banshee 4 unseen", report);
    }

    /// <summary>Breaks if a won run reads like one that just ran out.</summary>
    [Fact]
    public void ItSaysWhenTheLevelWasCleared() =>
        Assert.Contains("cleared at tick 40", RunReport.Of(Record(cleared: new LogEntry.Cleared(40)), playback: null));

    /// <summary>Breaks if a finding, what was meant to happen or its strip is left out.</summary>
    [Fact]
    public void ItListsEachFindingWithItsStrip()
    {
        var finding = new ReportedFinding(new Finding("motion", "jump", 40, 20, 4, "moved too far"), 3, ["t=19 MeleeSwing entity 0"], Clip);

        string report = RunReport.Of(Record(), Played(findings: finding));

        Assert.Contains("moved too far", report);
        Assert.Contains("MeleeSwing", report);
        Assert.Contains($"({RunFolder.ClipsName}/{Clip})", report);
    }

    /// <summary>Breaks if findings from a replay that went another way are passed off as the run's.</summary>
    [Fact]
    public void ItSaysWhenTheReplayWentAnotherWay()
    {
        string sound = RunReport.Of(Record(), Played());
        string strayed = RunReport.Of(Record(), Played(firstDifferentTick: 30));

        Assert.DoesNotContain("another way", sound);
        Assert.Contains("another way at tick 30", strayed);
    }

    /// <summary>Breaks if a verdict is not written as its word beside the strip it judged, or the reviewer's note is left out.</summary>
    [Fact]
    public void ItListsEachVerdictWithItsStrip()
    {
        var review = new ReviewRun("a-model", [], [new ClipVerdict(Clip, Verdict.Fault, "the sword is swung")]);

        string report = RunReport.Of(Record(), Played(), review: review);

        Assert.Contains($"- **fault** [{Clip}]({RunFolder.ClipsName}/{Clip}): the sword is swung", report);
    }

    /// <summary>Breaks if a report leaves out what is needed to play the run again.</summary>
    [Fact]
    public void ItSaysTheSeedAndDifficulty() => Assert.Contains("seed: 7; difficulty: easy;", RunReport.Of(Record(), playback: null));
}
