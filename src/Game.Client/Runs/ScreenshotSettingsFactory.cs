using Game.Client.Commands;

namespace Game.Client.Runs;

public static class ScreenshotSettingsFactory
{
    /// <summary>Null when there is no prefix: the run takes no screenshots. The ticks are --ticks, else the fixed scene's.</summary>
    public static ScreenshotSettings? FromOptions(string? prefix, bool debugPasses) =>
        prefix == null ? null : new ScreenshotSettings(prefix, debugPasses, Options.ShotTickOverride ?? FixedScene.ShotTicks);
}
