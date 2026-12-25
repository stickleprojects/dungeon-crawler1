using System;
using System.IO;
using Game.Client.Diagnostics;
using Xunit;

namespace Game.Client.Tests;

public sealed class LevelShownReportTests
{
    const string Map = "any-map.tmj";
    static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly TimeSpan Uptime = TimeSpan.FromMilliseconds(2500); // how long the process had run when the clock reads Now
    const double LoadMs = 750;

    readonly FakeClock _clock = new(Now);
    readonly StringWriter _output = new();

    LevelShownReport NewReport() => new(_clock, Now - Uptime, Map, _output);

    // Breaks if the line is written when the load begins, before anything is on screen.
    [Fact]
    public void Nothing_is_written_before_a_frame_is_presented()
    {
        NewReport();
        Assert.Empty(_output.ToString());
    }

    // Breaks if a time is taken from the wrong start, in the wrong unit, or a key is renamed under the scripts.
    [Fact]
    public void The_first_presented_frame_writes_the_map_and_both_times_in_milliseconds()
    {
        var report = NewReport();
        _clock.AdvanceMs(LoadMs);
        report.FramePresented();
        Assert.Equal($"{LevelShownReport.Tag} map={Map} sinceStartMs={Uptime.TotalMilliseconds} sinceLoadMs={LoadMs}{Environment.NewLine}", _output.ToString());
    }

    // Breaks if every frame writes, which would flood the log.
    [Fact]
    public void Later_frames_write_nothing_more()
    {
        var report = NewReport();
        report.FramePresented();
        string first = _output.ToString();
        report.FramePresented();
        Assert.Equal(first, _output.ToString());
    }

    // Breaks if a line with no map name can be written.
    [Fact]
    public void A_blank_map_name_is_refused()
    {
        var error = Assert.Throws<ArgumentException>(() => new LevelShownReport(_clock, Now, " ", _output));
        Assert.Equal("mapName", error.ParamName);
    }

    // Breaks if a start time in the future is accepted and a negative time reported.
    [Fact]
    public void A_process_start_after_now_is_refused()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => new LevelShownReport(_clock, Now + Uptime, Map, _output));
        Assert.Equal("processStartUtc", error.ParamName);
    }
}
