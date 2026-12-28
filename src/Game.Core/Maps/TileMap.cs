using System;
using System.Collections.Generic;
using Game.Core.Combat;

namespace Game.Core.Maps;

/// <summary>A grid of tiles. Each tile has a wall height in tiles (0 is floor) and a <see cref="TerrainType"/>.</summary>
public sealed class TileMap
{
    /// <summary>From a tile's corner to its centre, in units, along x and z.</summary>
    public const float TileCentre = 0.5f;

    /// <summary>The middle of a tile, on the ground.</summary>
    public static Vec3 CentreOf(int x, int z) => new(x + TileCentre, 0f, z + TileCentre);

    /// <summary>Stands for a wall too high to pass: outside the map, and a tile that bars the way as seen by <see cref="For"/>.</summary>
    const float ImpassableHeight = 99f;
    const char FireLetter = '~', ChasmLetter = ':', WaterLetter = 'w', MudLetter = 'u';

    readonly float[] _heights;
    readonly TerrainType[] _terrain;
    /// <summary>How much each tile hinders the creature this map is seen by; null when nothing does.</summary>
    readonly float[]? _hindrance;
    /// <summary>The maps <see cref="For"/> has made, so each is made once.</summary>
    readonly Dictionary<Hindrances, TileMap> _seen = new();
    public int Width { get; }
    public int Depth { get; }

    /// <param name="terrain">What each tile is underfoot; null leaves them all open.</param>
    public TileMap(int width, int depth, float[] heights, TerrainType[]? terrain = null)
    {
        if (heights.Length != width * depth) throw new ArgumentException("heights length must be width * depth");
        if (terrain != null && terrain.Length != width * depth) throw new ArgumentException("terrain length must be width * depth");
        Width = width; Depth = depth; _heights = heights;
        _terrain = terrain ?? new TerrainType[width * depth];
    }

    TileMap(TileMap of, float[] heights, float[] hindrance) : this(of.Width, of.Depth, heights, of._terrain) => _hindrance = hindrance;

    public bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < Width && z < Depth;

    /// <summary>Wall height of a tile; outside the map counts as a very high wall.</summary>
    public float HeightAt(int x, int z) => InBounds(x, z) ? _heights[z * Width + x] : ImpassableHeight;

    /// <summary>What a tile is underfoot (walls aside).</summary>
    public TerrainType TerrainAt(int x, int z) => InBounds(x, z) ? _terrain[z * Width + x] : TerrainType.Open;

    /// <summary>How much a tile slows whatever this map is seen by (<see cref="For"/>): 0 on the map itself.</summary>
    public float HindranceAt(int x, int z) => _hindrance != null && InBounds(x, z) ? _hindrance[z * Width + x] : 0f;

    public float WallHeightAt(float x, float z) => HeightAt((int)MathF.Floor(x), (int)MathF.Floor(z));

    /// <summary>True if no wall tile lies on the straight ground line between the two points (used so melee, chests and banshee attacks do not reach through walls).</summary>
    public bool LineClear(float x0, float z0, float x1, float z1) =>
        FireballTrace.Trace(this, new Vec3(x0, 0f, z0), new Vec3(x1, 0f, z1), 0f).Outcome == FireballOutcome.Landed;

    /// <summary>Close enough for a touch-range action, and no wall in between.</summary>
    internal bool InReach(Vec3 a, Vec3 b, float range) => a.GroundDistanceTo(b) <= range && LineClear(a.X, a.Z, b.X, b.Z);

    /// <summary>
    /// The map as something hindered this way finds it: a tile it cannot enter is a wall to it, so paths, room beside walls and
    /// straight walks all keep off it, and a tile that slows it says by how much (<see cref="HindranceAt"/>). Not for sight or shots,
    /// which only real walls (this map) stop.
    /// </summary>
    public TileMap For(Hindrances hindrances)
    {
        if (!_seen.TryGetValue(hindrances, out var seen)) _seen[hindrances] = seen = Seen(hindrances);
        return seen;
    }

    TileMap Seen(Hindrances hindrances)
    {
        if (Array.TrueForAll(_terrain, terrain => hindrances.Of(terrain) <= 0f)) return this;
        var heights = (float[])_heights.Clone();
        var hindrance = new float[heights.Length];
        for (int i = 0; i < heights.Length; i++)
        {
            hindrance[i] = hindrances.Of(_terrain[i]);
            if (hindrances.Bars(_terrain[i])) heights[i] = ImpassableHeight;
        }
        return new TileMap(this, heights, hindrance);
    }

    public bool IsFloor(int x, int z) => InBounds(x, z) && _heights[z * Width + x] <= 0f;

    /// <summary>Rows of text, one per z: '.' floor, 'l' 0.5, 'm' 1.0, '#' 2.0, 'H' 3.0, 'T' 6.0; floor with terrain: '~' fire, ':' chasm, 'w' water, 'u' mud.</summary>
    public static TileMap FromRows(params string[] rows)
    {
        int depth = rows.Length, width = rows[0].Length;
        var h = new float[width * depth];
        var terrain = new TerrainType[width * depth];
        for (int z = 0; z < depth; z++)
        {
            if (rows[z].Length != width) throw new ArgumentException("rows must be the same length");
            for (int x = 0; x < width; x++)
            {
                terrain[z * width + x] = rows[z][x] switch
                {
                    FireLetter => TerrainType.Fire,
                    ChasmLetter => TerrainType.Chasm,
                    WaterLetter => TerrainType.Water,
                    MudLetter => TerrainType.Mud,
                    _ => TerrainType.Open,
                };
                h[z * width + x] = rows[z][x] switch
                {
                    '.' or FireLetter or ChasmLetter or WaterLetter or MudLetter => 0f,
                    'l' => 0.5f,
                    'm' => 1f,
                    '#' => 2f,
                    'H' => 3f,
                    'T' => 6f,
                    var c => throw new ArgumentException($"unknown tile '{c}'"),
                };
            }
        }
        return new TileMap(width, depth, h, terrain);
    }
}
