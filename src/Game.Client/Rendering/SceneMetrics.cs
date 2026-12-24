using Game.Client.Cameras;

namespace Game.Client.Rendering;

/// <summary>
/// Sizes in world units that the scene builder, the hit boxes and the script targets must agree on. A tap that looks like a hit misses
/// when the box the player sees and the box the hit test uses differ, so each number is defined here once.
/// </summary>
public static class SceneMetrics
{
    /// <summary>Heights travel through textures as bytes: units / MaxWallHeightUnits * 255. The shaders decode with "* 4" (Lit.fx where it reads HeightTex; Sprite.fx gets heights already divided by 4 through the sprite tint), so changing this alone makes every shadow and height wrong.</summary>
    public const float MaxWallHeightUnits = 4f;

    /// <summary>Map tile corner to tile centre, in world units.</summary>
    public const float TileCentreUnits = 0.5f;

    // The hero and banshee body box, in world units. The two meanings of 0.9 are two names so that changing one cannot move the other.
    public const float BodyHeightUnits = 1.8f;
    public const float BodyWidthUnits = 0.9f;
    public const float BodyHalfWidthUnits = BodyWidthUnits / 2f; // kept as a float so (int)(half * ppu) is not (int)(width * ppu) / 2
    public const float BodyHalfHeightUnits = BodyHeightUnits / 2f; // body centre height, for the fade centre and the script targets

    /// <summary>Height of the body box on screen in internal px (it stands on the floor plane, so Cos30 foreshortens it).</summary>
    public static float BodyHeightPx(float ppu) => BodyHeightUnits * ppu * Camera.Cos30;
}
