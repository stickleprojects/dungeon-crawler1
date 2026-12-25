using System;
using Game.Core.Combat;

namespace Game.Core.Maps;

/// <summary>A grid of tiles. Each tile has a wall height in tiles; 0 is floor.</summary>
public sealed class TileMap
{
    readonly float[] _heights;
    public int Width { get; }
    public int Depth { get; }

    public TileMap(int width, int depth, float[] heights)
    {
        if (heights.Length != width * depth) throw new ArgumentException("heights length must be width * depth");
        Width = width; Depth = depth; _heights = heights;
    }

    public bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < Width && z < Depth;

    /// <summary>Wall height of a tile; outside the map counts as a very high wall.</summary>
    public float HeightAt(int x, int z) => InBounds(x, z) ? _heights[z * Width + x] : 99f;

    public float WallHeightAt(float x, float z) => HeightAt((int)MathF.Floor(x), (int)MathF.Floor(z));

    /// <summary>True if no wall tile lies on the straight ground line between the two points (used so melee, chests and banshee attacks do not reach through walls).</summary>
    public bool LineClear(float x0, float z0, float x1, float z1) =>
        FireballTrace.Trace(this, new Vec3(x0, 0f, z0), new Vec3(x1, 0f, z1), 0f).Outcome == FireballOutcome.Landed;

    public bool IsFloor(int x, int z) => InBounds(x, z) && _heights[z * Width + x] <= 0f;

    /// <summary>Rows of text, one per z: '.' floor, 'l' 0.5, 'm' 1.0, '#' 2.0, 'H' 3.0, 'T' 6.0.</summary>
    public static TileMap FromRows(params string[] rows)
    {
        int depth = rows.Length, width = rows[0].Length;
        var h = new float[width * depth];
        for (int z = 0; z < depth; z++)
        {
            if (rows[z].Length != width) throw new ArgumentException("rows must be the same length");
            for (int x = 0; x < width; x++)
                h[z * width + x] = rows[z][x] switch
                {
                    '.' => 0f, 'l' => 0.5f, 'm' => 1f, '#' => 2f, 'H' => 3f, 'T' => 6f,
                    var c => throw new ArgumentException($"unknown tile '{c}'"),
                };
        }
        return new TileMap(width, depth, h);
    }
}
