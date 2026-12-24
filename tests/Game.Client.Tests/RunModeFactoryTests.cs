using Xunit;
using Game.Client.Commands;
using Game.Client.Launch;
using Game.Client.Runs;
using Game.Client.Tuning;

namespace Game.Client.Tests;

public sealed class RunModeFactoryTests
{
    const string TracePath = "trace.csv";
    static readonly ScreenshotSettings _anyScreenshotSettings = new("shot", DebugPasses: false, Ticks: FixedScene.ShotTicks);

    static RunMode Make(RunOptions run, ScreenshotSettings? screenshots) => RunModeFactory.FromOptions(run, new DiagnosticsOptions(), screenshots);

    [Fact]
    public void A_run_with_nothing_asked_for_is_live() => Assert.IsType<LiveRun>(Make(new RunOptions(), null));

    [Fact]
    public void Screenshot_settings_make_a_screenshot_run() => Assert.IsType<ScreenshotRun>(Make(new RunOptions(), _anyScreenshotSettings));

    [Fact]
    public void A_trace_with_screenshots_makes_a_trace_run() =>
        Assert.IsType<TraceRun>(Make(new RunOptions { JitterTrace = TracePath }, _anyScreenshotSettings));

    [Fact]
    public void A_trace_without_screenshots_is_rejected()
    {
        var thrown = Assert.Throws<InputFormatException>(() => Make(new RunOptions { JitterTrace = TracePath }, null));
        Assert.Equal(RunOptions.JitterTraceOption, thrown.Property);
    }

    [Fact]
    public void Tune_mode_wins_over_a_trace() => Assert.IsType<TuneRun>(Make(new RunOptions { TuneMode = true, JitterTrace = TracePath }, null));

    [Fact]
    public void A_play_script_replaces_the_fixed_scene_in_a_screenshot_run() =>
        Assert.False(Make(new RunOptions { PlayScript = "0,tap,banshee" }, _anyScreenshotSettings).UsesFixedScene);
}
