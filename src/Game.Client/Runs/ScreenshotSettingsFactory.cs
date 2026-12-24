using System.Linq;
using Game.Client.Commands;
using Game.Client.Launch;

namespace Game.Client.Runs;

public static class ScreenshotSettingsFactory
{
    /// <summary>Null when there is no prefix: the run takes no screenshots. The ticks are --ticks, else the fixed scene's.</summary>
    public static ScreenshotSettings? FromOptions(RunOptions run, string? prefix, bool debugPasses) =>
        prefix == null ? null : new ScreenshotSettings(prefix, debugPasses, run.ShotTicks?.ToArray() ?? FixedScene.ShotTicks);
}
