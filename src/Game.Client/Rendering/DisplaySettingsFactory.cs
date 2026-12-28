using Game.Core.Maps;
using System;
using Microsoft.Xna.Framework;

using Game.Client.Launch;

namespace Game.Client.Rendering;

/// <summary>Chooses the window size for a run, so that <see cref="GameShell"/> does not know what kind of device or run it is sized for.</summary>
public static class DisplaySettingsFactory
{
    const float DesktopWindowHeightPx = 704f;
    const int ScreenshotWindowWidthPx = 1024; // the reference images are 1024 wide
    const float PhoneInternalWidthPx = MapLimits.ViewWidthPx; // 2340 px wide phone / (1080 px high / 176 internal px, rounded down to a whole scale of 6); valid at the default height only

    /// <summary>
    /// The window is the override when there is one (--window, or the Android screen size). Otherwise its height is the whole multiple of the internal
    /// height nearest the desktop height. Screenshots keep the reference images' width; a live window gets the phone's shape, so it shows the same
    /// amount of room as the phone and not a narrower, more zoomed view.
    /// </summary>
    public static DisplaySettings Create(int internalHeightPx, bool isScreenshot, Point? windowOverride)
    {
        if (windowOverride.HasValue) return new DisplaySettings(windowOverride.Value.X, windowOverride.Value.Y, internalHeightPx);
        int scale = Math.Max(1, (int)MathF.Round(DesktopWindowHeightPx / internalHeightPx));
        int width = isScreenshot ? ScreenshotWindowWidthPx : (int)(PhoneInternalWidthPx * internalHeightPx / RenderOptions.DefaultInternalHeightPx) * scale;
        return new DisplaySettings(width, internalHeightPx * scale, internalHeightPx);
    }
}
