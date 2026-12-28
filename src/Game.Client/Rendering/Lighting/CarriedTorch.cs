using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;

namespace Game.Client.Rendering.Lighting;

/// <summary>Where the light and the flame of the torch the hero carries are: beside him, on the screen's right.</summary>
public static class CarriedTorch
{
    /// <summary>Units along +x and -z from the hero, which is to the right on screen: the flame then stands just clear of his body.</summary>
    public const float SideOffsetUnits = 0.35f;
    /// <summary>The light is above his head: at hand height, this close, it washes him out.</summary>
    public const float LightHeightUnits = 1.9f;
    /// <summary>The flame is drawn at about the height of a raised hand.</summary>
    public const float FlameHeightUnits = 1.3f;
    /// <summary>Share of a wall torch's light; more washes the hero out, less is hardly seen beside a wall torch.</summary>
    public const float Brightness = 0.75f;
    /// <summary>The flame's size as a share of a wall torch's.</summary>
    public const float FlameScale = 0.75f;

    /// <summary>
    /// The floor point the torch is over, or false when the hero's torch is not lit. It never leaves the hero's side of a wall: beside a
    /// wall the torch is over the hero himself, since a light inside a wall's tile would shine through that wall.
    /// </summary>
    /// <param name="heroPos">Where the hero is drawn this frame.</param>
    public static bool TryPlace(Entity hero, Vec3 heroPos, TileMap map, out (float X, float Z) at)
    {
        at = (heroPos.X, heroPos.Z);
        if (!hero.Loadout.TorchLit) return false;
        var side = new Vec3(heroPos.X + SideOffsetUnits, 0f, heroPos.Z - SideOffsetUnits);
        if (map.IsFloor(side.TileX, side.TileZ) && map.LineClear(heroPos.X, heroPos.Z, side.X, side.Z)) at = (side.X, side.Z);
        return true;
    }
}
