
using Game.Client.Launch;

namespace Game.Client.Cameras;

/// <summary>Decides how the camera behaves from the launch options, so that <see cref="GameShell"/> and the camera classes do not.</summary>
public static class CameraSettingsFactory
{
    /// <summary>
    /// Live play and the jitter trace are smooth; screenshots and tuning keep the old look (pixel-identical reference images),
    /// and --legacy-look forces it.
    /// </summary>
    public static CameraSettings FromOptions(RenderOptions render, RunOptions run, bool isScreenshot)
    {
        bool smooth = !render.LegacyLook && ((!isScreenshot && !run.TuneMode) || run.JitterTrace != null);
        return new CameraSettings(smooth, !render.NoSubpixel, render.EnemyBias, render.CamTau, render.Focus);
    }
}
