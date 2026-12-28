using System;
using Game.Core.Maps;
using Game.Client.Rendering.Scene;
using Microsoft.Xna.Framework;

namespace Game.Client.Rendering.Lighting;

/// <summary>
/// The map's wall heights as the light shader reads them to cast wall shadows (TileTex in Lit.fx): one texel per tile, row by row in z,
/// the height in red as 0..<see cref="SceneMetrics.MaxWallHeightUnits"/> units over 0..255.
/// </summary>
public static class WallHeightTexels
{
    /// <summary>A wall above the largest height a texel holds is stored as that height: no light hangs above it.</summary>
    public static Color[] Of(TileMap map)
    {
        var texels = new Color[map.Width * map.Depth];
        for (int z = 0; z < map.Depth; z++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                float share = Math.Min(1f, map.HeightAt(x, z) / SceneMetrics.MaxWallHeightUnits);
                texels[z * map.Width + x] = new Color((byte)MathF.Round(share * byte.MaxValue), (byte)0, (byte)0);
            }
        }
        return texels;
    }
}
