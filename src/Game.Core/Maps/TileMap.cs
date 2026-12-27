using System;
using System.Collections.Generic;
using Game.Core.Combat;

namespace Game.Core.Maps;

/// <summary>A grid of tiles. Each tile has a wall height in tiles (0 is floor) and may have a <see cref="Blocker"/>.</summary>
public sealed class TileMap
{
    /// <summary>Stands for a wall too high to pass: outside the map, and a blocked tile as seen by <see cref="For"/>.</summary>
    const float ImpassableHeight = 99f;
    const char FireLetter = '~', ChasmLetter = ':', WaterLetter = 'w';

    readonly float[] _heights;
    readonly Blocker[] _blockers;
    /// <summary>The maps <see cref="For"/> has made, so each is made once.</summary>
    readonly Dictionary<Blocker, TileMap> _seen = new();
    public int Width { get; }
    public int Depth { get; }

    /// <param name="blockers">What bars each tile; null bars none.</param>
    public TileMap(int width, int depth, float[] heights, Blocker[]? blockers = null)
    {
        if (heights.Length != width * depth) throw new ArgumentException("heights length must be width * depth");
        if (blockers != null && blockers.Length != width * depth) throw new ArgumentException("blockers length must be width * depth");
        Width = width; Depth = depth; _heights = heights;
        _blockers = blockers ?? new Blocker[width * depth];
    }

    public bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < Width && z < Depth;

    /// <summary>Wall height of a tile; outside the map counts as a very high wall.</summary>
    public float HeightAt(int x, int z) => InBounds(x, z) ? _heights[z * Width + x] : ImpassableHeight;

    /// <summary>What bars a tile of the map (walls aside).</summary>
    public Blocker BlockerAt(int x, int z) => InBounds(x, z) ? _blockers[z * Width + x] : Blocker.None;

    public float WallHeightAt(float x, float z) => HeightAt((int)MathF.Floor(x), (int)MathF.Floor(z));

    /// <summary>True if no wall tile lies on the straight ground line between the two points (used so melee, chests and banshee attacks do not reach through walls).</summary>
    public bool LineClear(float x0, float z0, float x1, float z1) =>
        FireballTrace.Trace(this, new Vec3(x0, 0f, z0), new Vec3(x1, 0f, z1), 0f).Outcome == FireballOutcome.Landed;

    /// <summary>
    /// The map as something that can cross these blockers finds it: every other blocked tile is a wall to it, so paths, room beside
    /// walls and straight walks all keep off it. Not for sight or shots, which only real walls (this map) stop.
    /// </summary>
    public TileMap For(Blocker crossed)
    {
        if (!_seen.TryGetValue(crossed, out var seen)) _seen[crossed] = seen = WithWallsWhereBarred(crossed);
        return seen;
    }

    TileMap WithWallsWhereBarred(Blocker crossed)
    {
        float[]? heights = null;
        for (int i = 0; i < _blockers.Length; i++)
        {
            if ((_blockers[i] & ~crossed) == Blocker.None) continue;
            heights ??= (float[])_heights.Clone();
            heights[i] = ImpassableHeight;
        }
        return heights == null ? this : new TileMap(Width, Depth, heights);
    }

    public bool IsFloor(int x, int z) => InBounds(x, z) && _heights[z * Width + x] <= 0f;

    /// <summary>Rows of text, one per z: '.' floor, 'l' 0.5, 'm' 1.0, '#' 2.0, 'H' 3.0, 'T' 6.0; floor with a blocker: '~' fire, ':' chasm, 'w' water.</summary>
    public static TileMap FromRows(params string[] rows)
    {
        int depth = rows.Length, width = rows[0].Length;
        var h = new float[width * depth];
        var blockers = new Blocker[width * depth];
        for (int z = 0; z < depth; z++)
        {
            if (rows[z].Length != width) throw new ArgumentException("rows must be the same length");
            for (int x = 0; x < width; x++)
            {
                blockers[z * width + x] = rows[z][x] switch { FireLetter => Blocker.Fire, ChasmLetter => Blocker.Chasm, WaterLetter => Blocker.Water, _ => Blocker.None };
                h[z * width + x] = rows[z][x] switch
                {
                    '.' or FireLetter or ChasmLetter or WaterLetter => 0f, 'l' => 0.5f, 'm' => 1f, '#' => 2f, 'H' => 3f, 'T' => 6f,
                    var c => throw new ArgumentException($"unknown tile '{c}'"),
                };
            }
        }
        return new TileMap(width, depth, h, blockers);
    }
}
