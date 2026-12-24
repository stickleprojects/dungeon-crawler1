using System;
using Xunit;
using Game.Client.Cameras;

namespace Game.Client.Tests;

[Collection(HeadlessCollection.Name)] // changes the static Options
public sealed class CameraSettingsFactoryTests : IDisposable
{
    readonly OptionsSnapshot _options = new();

    public void Dispose() => _options.Dispose();

    [Theory]
    [InlineData(false, false, false, false, true)]  // live play
    [InlineData(true, false, false, false, false)]  // screenshot
    [InlineData(false, true, false, false, false)]  // tuning
    [InlineData(true, false, true, false, true)]    // jitter trace
    [InlineData(false, false, false, true, false)]  // legacy look
    public void Camera_is_smooth_for_live_play_and_the_jitter_trace(bool screenshot, bool tune, bool trace, bool legacy, bool smooth)
    {
        Options.TuneMode = tune;
        Options.JitterTrace = trace ? "trace.csv" : null;
        Options.LegacyLook = legacy;
        Assert.Equal(smooth, CameraSettingsFactory.FromOptions(screenshot).Smooth);
    }

    [Fact]
    public void Camera_options_are_carried_into_the_settings()
    {
        Options.NoSubpixel = true;
        Options.EnemyBias = 0.2f;
        Options.CamTau = 0.18f;
        Options.FocusOverride = new Microsoft.Xna.Framework.Vector2(3f, 4f);
        var settings = CameraSettingsFactory.FromOptions(isScreenshot: false);
        Assert.Equal((false, 0.2f, 0.18f, (3f, 4f)), (settings.Subpixel, settings.EnemyBias, settings.EaseSeconds, settings.FocusOverride!.Value));
    }
}
