using System;
using System.IO;
using System.Linq;
using Game.Client.Diagnostics;
using Game.Client.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Diagnostics;

public sealed class LevelShownReportTests
{
    const string Map = "any-map.tmj";
    static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly TimeSpan Uptime = TimeSpan.FromMilliseconds(2500); // how long the process had run when the clock reads Now
    const double StageMs = 100; // the first stage's time; each later one takes this much longer than the one before

    readonly FakeClock _clock = new(Now);
    readonly StringWriter _output = new();

    LevelShownReport NewReport() => new(_clock, Now - Uptime, _output);

    // Breaks if the line is written when the load begins, before anything is on screen.
    [Fact]
    public void Nothing_is_written_before_a_frame_is_presented()
    {
        NewReport();
        Assert.Empty(_output.ToString());
    }

    /// <summary>Ends every stage that <see cref="LevelShownReport.StageDone"/> takes, giving each a different time.</summary>
    void EndStages(LevelShownReport report)
    {
        foreach (var stage in Enum.GetValues<LoadStage>().Where(stage => stage != LoadStage.FirstFrame))
        {
            _clock.AdvanceMs(StageMs * ((int)stage + 1));
            report.StageDone(stage);
        }
    }

    // Breaks if a time is taken from the wrong start, in the wrong unit, or a key is renamed under the scripts.
    [Fact]
    public void The_first_presented_frame_writes_the_map_the_totals_and_each_stage_in_milliseconds()
    {
        var report = NewReport();
        EndStages(report);
        _clock.AdvanceMs(StageMs * 6);
        report.FramePresented(Map);
        Assert.Equal($"{LevelShownReport.Tag} map={Map} sinceStartMs={Uptime.TotalMilliseconds} sinceLoadMs=2100 "
            + $"levelMs=100 deviceMs=200 spritesMs=300 shadersMs=400 setupMs=500 firstFrameMs=600{Environment.NewLine}", _output.ToString());
    }

    // Breaks if the time the player spends at the start screen is counted as loading.
    [Fact]
    public void A_wait_between_stages_is_in_no_stage_and_not_in_the_time_since_the_load()
    {
        var report = NewReport();
        foreach (var stage in Enum.GetValues<LoadStage>().Where(stage => stage != LoadStage.FirstFrame))
        {
            _clock.AdvanceMs(StageMs);
            report.StageDone(stage);
            if (stage != LoadStage.Device) continue;
            _clock.AdvanceMs(StageMs * 100);
            report.WaitDone();
        }
        _clock.AdvanceMs(StageMs);
        report.FramePresented(Map);
        Assert.Contains(" sinceLoadMs=600 levelMs=100 deviceMs=100 spritesMs=100 ", _output.ToString());
    }

    // Breaks if a stage can be skipped or repeated, which would put a time under the wrong name.
    [Theory]
    [InlineData(LoadStage.Device)]
    [InlineData(LoadStage.FirstFrame)]
    public void A_stage_out_of_order_is_refused_by_name(LoadStage stage)
    {
        var error = Assert.Throws<InvalidOperationException>(() => NewReport().StageDone(stage));
        Assert.Contains($"{stage} is out of order", error.Message);
    }

    // Breaks if a line can be written with stages missing.
    [Fact]
    public void A_frame_before_the_stages_have_ended_is_refused_naming_the_missing_one()
    {
        var error = Assert.Throws<InvalidOperationException>(() => NewReport().FramePresented(Map));
        Assert.Contains($"stage {LoadStage.Level} ended", error.Message);
    }

    // Breaks if every frame writes, which would flood the log.
    [Fact]
    public void Later_frames_write_nothing_more()
    {
        var report = NewReport();
        EndStages(report);
        report.FramePresented(Map);
        string first = _output.ToString();
        report.FramePresented(Map);
        Assert.Equal(first, _output.ToString());
    }

    // Breaks if a line with no map name can be written.
    [Fact]
    public void A_blank_map_name_is_refused()
    {
        var report = NewReport();
        EndStages(report);
        var error = Assert.Throws<ArgumentException>(() => report.FramePresented(" "));
        Assert.Equal("mapName", error.ParamName);
    }

    // Breaks if a start time in the future is accepted and a negative time reported.
    [Fact]
    public void A_process_start_after_now_is_refused()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => new LevelShownReport(_clock, Now + Uptime, _output));
        Assert.Equal("processStartUtc", error.ParamName);
    }
}
