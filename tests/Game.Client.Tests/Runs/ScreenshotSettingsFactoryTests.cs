using Xunit;
using Game.Client.Commands;
using Game.Client.Launch;
using Game.Client.Runs;

namespace Game.Client.Tests.Runs;

public sealed class ScreenshotSettingsFactoryTests
{
    const string Prefix = "out/shot";

    [Fact]
    public void No_prefix_means_no_screenshots()
    {
        Assert.Null(ScreenshotSettingsFactory.FromOptions(new RunOptions(), null, debugPasses: true));
    }

    [Fact]
    public void Ticks_are_the_fixed_scenes_when_none_are_given() =>
        Assert.Equal(FixedScene.ShotTicks, ScreenshotSettingsFactory.FromOptions(new RunOptions(), Prefix, debugPasses: false)!.Ticks);

    [Fact]
    public void Ticks_given_at_launch_win()
    {
        var run = new RunOptions { ShotTicks = [3, 5] };
        Assert.Equal(run.ShotTicks, ScreenshotSettingsFactory.FromOptions(run, Prefix, debugPasses: false)!.Ticks);
    }
}
