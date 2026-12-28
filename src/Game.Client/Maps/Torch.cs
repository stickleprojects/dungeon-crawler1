using Game.Client.Rendering.Scene;

namespace Game.Client.Maps;

/// <summary>A torch on a wall tile. The face direction is the map direction it faces, as two floats (x and z) so the type has no MonoGame vector.</summary>
public readonly record struct Torch(int TileX, int TileZ, float FaceDirX, float FaceDirZ)
{
    /// <summary>Torches hang on the room-side face of their wall tile: half a tile from the tile centre. The light sits a bit further out (<see cref="Rendering.Lighting.SceneLights"/> adds that).</summary>
    public const float MountOffsetUnits = 0.5f;

    /// <summary>Height of the flame above the floor, in world units; the flame sprite and the jitter trace window sit here.</summary>
    public const float FlameHeightUnits = 1.85f;

    /// <summary>Where the torch hangs, on the floor plane: the room-side face of its wall tile.</summary>
    public (float X, float Z) MountPoint
    {
        get
        {
            float groundX = TileX + SceneMetrics.TileCentreUnits + FaceDirX * MountOffsetUnits;
            float groundZ = TileZ + SceneMetrics.TileCentreUnits + FaceDirZ * MountOffsetUnits;
            return (groundX, groundZ);
        }
    }
}
