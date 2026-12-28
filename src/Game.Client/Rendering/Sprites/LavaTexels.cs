using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Game.Client.Rendering.Sprites;

/// <summary>
/// The colour picture of the lava style, made from the floor's: the same shape (so the tiles fit as the floor's do), filled with a
/// blotchy molten pattern. It is drawn by the game, not exported: there is no model to render it from.
/// </summary>
public static class LavaTexels
{
    /// <summary>The side of one blotch of one colour, in pixels: smaller is noise, larger reads as paving.</summary>
    public const int GrainPx = 2;

    // Hand-picked, darkest to brightest. A colour appears as often as it is listed, so the pool is mostly orange with some crust.
    static readonly Color Crust = new(96, 26, 12), Red = new(186, 52, 10), Orange = new(240, 108, 16), Yellow = new(255, 190, 52);
    public static readonly IReadOnlyList<Color> Ramp = new[] { Crust, Red, Red, Orange, Orange, Orange, Orange, Yellow };

    // Large odd primes: they scatter neighbouring blotches, so the pattern does not repeat from tile to tile.
    const uint HashX = 73856093u, HashY = 19349663u;
    const int HashShift = 13;

    /// <param name="floor">The floor's colour picture, row by row.</param>
    /// <param name="width">Its width in pixels.</param>
    public static Color[] Of(IReadOnlyList<Color> floor, int width)
    {
        var texels = new Color[floor.Count];
        for (int i = 0; i < floor.Count; i++)
        {
            if (floor[i].A == 0) continue;
            uint hash = (uint)(i % width / GrainPx) * HashX ^ (uint)(i / width / GrainPx) * HashY;
            hash ^= hash >> HashShift;
            var colour = Ramp[(int)(hash % (uint)Ramp.Count)];
            texels[i] = new Color(colour.R, colour.G, colour.B, floor[i].A);
        }
        return texels;
    }
}
