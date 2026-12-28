namespace Game.Client.Rendering.Scene;

/// <summary>
/// Sizes in world units that the scene builder, the hit boxes and the script targets must agree on. A tap that looks like a hit misses
/// when the box the player sees and the box the hit test uses differ, so each number is defined here once.
/// </summary>
public static class SceneMetrics
{
    /// <summary>Heights travel through textures as bytes: units / MaxWallHeightUnits * 255. Lit.fx decodes them with HEIGHTSCALE (HeightTex and TileTex; Sprite.fx gets heights already divided by 4 through the sprite tint), so changing this alone makes every shadow and height wrong.</summary>
    public const float MaxWallHeightUnits = 4f;

    /// <summary>Map tile corner to tile centre, in world units.</summary>
    public const float TileCentreUnits = Core.Maps.TileMap.TileCentre;
}
