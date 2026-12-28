using Game.Core.Maps;
using System;
using Game.Core;

namespace Game.Bots;

/// <summary>
/// What a player has in front of him: the client camera's frame, centred on the hero (roughly 28 x 25 units, the view turned 45
/// degrees). The view's size and tilt are <see cref="MapLimits"/>'s; the rest are copies of the client's, which a bot may not
/// reference, so if the camera changes, change them here. Heights and the buttons drawn over the picture are not counted.
/// </summary>
public static class ScreenView
{
    /// <summary>The phone's internal view in pixels.</summary>
    const float WidthPx = MapLimits.ViewWidthPx, HeightPx = MapLimits.ViewHeightPx;
    const float PixelsPerUnit = MapLimits.PixelsPerUnit;
    /// <summary>The hero is drawn this share of the height from the top (Camera.FocusHeightShare).</summary>
    const float HeroHeightShare = 0.64f;
    /// <summary>The isometric projection: the tilt, and the 45 degree turn of the map (Camera.Inv2).</summary>
    const float Tilt = MapLimits.GroundForeshortening, Turn = 0.70710678f;

    const float HalfWidth = WidthPx / (2f * PixelsPerUnit);
    /// <summary>How far the frame reaches up and down the screen from the hero, measured on the floor.</summary>
    const float Depth = HeightPx / (Tilt * PixelsPerUnit), Above = Depth * HeroHeightShare, Below = Depth - Above;

    public static bool Shows(Vec3 hero, Vec3 point)
    {
        float dx = point.X - hero.X, dz = point.Z - hero.Z;
        float across = (dx - dz) * Turn, down = (dx + dz) * Turn;
        return MathF.Abs(across) <= HalfWidth && down >= -Above && down <= Below;
    }
}
