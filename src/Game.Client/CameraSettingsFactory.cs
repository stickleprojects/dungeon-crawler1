using Game.Client.Cameras;

namespace Game.Client;

/// <summary>Reads the camera's part of <see cref="Options"/>, so that <see cref="GameShell"/> and the camera classes do not.</summary>
public static class CameraSettingsFactory
{
    /// <summary>
    /// Live play and the jitter trace are smooth; screenshots and tuning keep the old look (pixel-identical reference images),
    /// and --legacy-look forces it.
    /// </summary>
    public static CameraSettings FromOptions(bool isScreenshot)
    {
        bool smooth = !Options.LegacyLook && ((!isScreenshot && !Options.TuneMode) || Options.JitterTrace != null);
        (float X, float Z)? focus = Options.FocusOverride.HasValue ? (Options.FocusOverride.Value.X, Options.FocusOverride.Value.Y) : null;
        return new CameraSettings(smooth, !Options.NoSubpixel, Options.EnemyBias, Options.CamTau, focus);
    }
}
