using Xunit;
using Game.Client.Commands;
using Game.Client.Runs;

namespace Game.Client.Tests;

[Collection(HeadlessCollection.Name)] // changes the static Options
public sealed class ScreenshotSettingsFactoryTests : System.IDisposable
{
    const string Prefix = "out/shot";

    readonly OptionsSnapshot _options = new();

    public void Dispose() => _options.Dispose();

    [Fact]
    public void No_prefix_means_no_screenshots()
    {
        Assert.Null(ScreenshotSettingsFactory.FromOptions(null, debugPasses: true));
    }

    [Fact]
    public void Ticks_are_the_fixed_scenes_when_none_are_given()
    {
        Options.ShotTickOverride = null;
        Assert.Equal(FixedScene.ShotTicks, ScreenshotSettingsFactory.FromOptions(Prefix, debugPasses: false)!.Ticks);
    }

    [Fact]
    public void Ticks_given_on_the_command_line_win()
    {
        Options.ShotTickOverride = [3, 5];
        Assert.Equal(Options.ShotTickOverride, ScreenshotSettingsFactory.FromOptions(Prefix, debugPasses: false)!.Ticks);
    }
}
