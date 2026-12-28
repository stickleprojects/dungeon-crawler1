namespace Game.Core.Maps;

/// <summary>
/// The numbers the map rules compare against. Core cannot see the client, so the light slots and the view are defined here and the
/// client's constants refer to them. Lit.fx restates the light slots, and the sprite sheets the pixels per unit.
/// </summary>
public static class MapLimits
{
    /// <summary>The point lights the light shader takes in one frame (Lit.fx; `LightBuffer.Capacity` in the client).</summary>
    public const int LightSlots = 8;
    /// <summary>A slot kept for a fireball and then its impact.</summary>
    public const int FireballLightSlots = 1;
    /// <summary>A slot kept for a torch the hero carries.</summary>
    public const int CarriedTorchLightSlots = 1;
    /// <summary>The most placed torches on one screen that are all lit even with a fireball in flight and the hero's torch alight: more, and some may stay dark.</summary>
    public const int MaxTorchesPerScreen = LightSlots - FireballLightSlots - CarriedTorchLightSlots;

    /// <summary>The internal view at the phone's shape (S24 FE), in pixels, and the pixels per world unit (from the sprite sheets).</summary>
    public const int ViewWidthPx = 390, ViewHeightPx = 176, PixelsPerUnit = 14;
    /// <summary>The camera looks down at 30 degrees, so a unit of ground running up the screen is drawn sin 30 = half a unit high.</summary>
    public const float GroundForeshortening = 0.5f;

    /// <summary>The floor one screen shows, across the screen: 390 / 14, about 28 units.</summary>
    public const float ScreenAcrossUnits = (float)ViewWidthPx / PixelsPerUnit;
    /// <summary>The floor one screen shows, up the screen: 176 / 14 is about 12.6 units of screen, so twice that, about 25 units, of floor.</summary>
    public const float ScreenDeepUnits = ViewHeightPx / (PixelsPerUnit * GroundForeshortening);

    /// <summary>
    /// The most enemies a map may place without a warning. A warning, not a cap: 30 with 8 lights is the only load measured at 60 fps on the
    /// phone (docs/performance-s24fe-2026-12-23.md), and more has not been tried. Raise it when a bigger load is measured.
    /// </summary>
    public const int MaxMeasuredEnemies = 30;
}
