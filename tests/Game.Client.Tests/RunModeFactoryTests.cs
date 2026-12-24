using System;
using Xunit;
using Game.Client.Commands;
using Game.Client.Runs;
using Game.Client.Tuning;

namespace Game.Client.Tests;

[Collection(HeadlessCollection.Name)] // changes the static Options
public sealed class RunModeFactoryTests : IDisposable
{
    const string TracePath = "trace.csv";
    static readonly ScreenshotSettings _anyScreenshotSettings = new("shot", DebugPasses: false, Ticks: FixedScene.ShotTicks);

    readonly OptionsSnapshot _options = new();

    public void Dispose() => _options.Dispose();

    [Fact]
    public void A_run_with_nothing_asked_for_is_live() => Assert.IsType<LiveRun>(RunModeFactory.FromOptions(null));

    [Fact]
    public void Screenshot_settings_make_a_screenshot_run() => Assert.IsType<ScreenshotRun>(RunModeFactory.FromOptions(_anyScreenshotSettings));

    [Fact]
    public void A_trace_with_screenshots_makes_a_trace_run()
    {
        Options.JitterTrace = TracePath;
        Assert.IsType<TraceRun>(RunModeFactory.FromOptions(_anyScreenshotSettings));
    }

    [Fact]
    public void A_trace_without_screenshots_is_rejected()
    {
        Options.JitterTrace = TracePath;
        var thrown = Assert.Throws<InputFormatException>(() => RunModeFactory.FromOptions(null));
        Assert.Equal(Options.JitterTraceOption, thrown.Property);
    }

    [Fact]
    public void Tune_mode_wins_over_a_trace()
    {
        Options.TuneMode = true;
        Options.JitterTrace = TracePath;
        Assert.IsType<TuneRun>(RunModeFactory.FromOptions(null));
    }

    [Fact]
    public void A_play_script_replaces_the_fixed_scene_in_a_screenshot_run()
    {
        Options.PlayScript = "0,tap,banshee";
        Assert.False(RunModeFactory.FromOptions(_anyScreenshotSettings).UsesFixedScene);
    }
}
