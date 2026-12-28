using System;
using Game.Client.Rendering.Scene;

namespace Game.Client.Runs;

/// <summary>Saves the frame, and the debug passes when asked, each time the screenshot clock reaches the next requested tick.</summary>
/// <param name="drawHud">Draws the HUD over the presented shot, given its width and height.</param>
internal sealed class ScreenshotCapture(ScreenshotSettings screenshotSettings, SceneTargets targets, WorldSession session, Action<int, int> drawHud)
{
    int _next;

    /// <summary>Call once per drawn frame. True when this call saved the last shot.</summary>
    public bool SaveIfDue()
    {
        if (_next >= screenshotSettings.Ticks.Length) return false;
        if (session.ShotClock != screenshotSettings.Ticks[_next]) return false;
        using (var shotTarget = targets.BeginShot())
        {
            shotTarget.Present();
            drawHud(shotTarget.Width, shotTarget.Height);
            string shotPath = $"{screenshotSettings.Prefix}-t{session.ShotClock:D3}{ShotFiles.PngExtension}";
            shotTarget.Save(shotPath);
            ShotFiles.Report(shotPath);
            if (screenshotSettings.DebugPasses)
            {
                foreach (string passPath in targets.SaveDebugPasses(screenshotSettings.Prefix, session.ShotClock)) ShotFiles.Report(passPath);
            }
        }
        _next++;
        return _next >= screenshotSettings.Ticks.Length;
    }
}
