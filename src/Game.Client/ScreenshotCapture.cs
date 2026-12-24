using System;

namespace Game.Client;

/// <summary>Saves the frame, and the debug passes when asked, each time the screenshot clock reaches the next requested tick.</summary>
/// <param name="drawHud">Draws the HUD over the presented shot, given its width and height.</param>
internal sealed class ScreenshotCapture(ScreenshotSettings settings, FramePainter painter, WorldSession session, Action<int, int> drawHud)
{
    int _next;

    /// <summary>Call once per drawn frame. True when this call saved the last shot.</summary>
    public bool SaveIfDue()
    {
        if (_next >= settings.Ticks.Length) return false;
        if (session.ShotClock != settings.Ticks[_next]) return false;
        using (var shotTarget = painter.BeginShot())
        {
            shotTarget.Present();
            drawHud(shotTarget.Width, shotTarget.Height);
            string shotPath = $"{settings.Prefix}-t{session.ShotClock:D3}{ShotFiles.PngExtension}";
            shotTarget.Save(shotPath);
            ShotFiles.Report(shotPath);
            if (settings.DebugPasses)
            {
                foreach (string passPath in painter.SaveDebugPasses(settings.Prefix, session.ShotClock)) ShotFiles.Report(passPath);
            }
        }
        _next++;
        return _next >= settings.Ticks.Length;
    }
}
