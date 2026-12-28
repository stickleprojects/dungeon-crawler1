using System.Linq;
using Game.Core;
using Game.Core.Maps;

namespace Game.Bots;

/// <summary>The land a bot has had on its screen. What it has not seen is to it a wall too high to pass.</summary>
public sealed class KnownMap
{
    const float UnseenHeight = 99f, FloorHeight = 0f;

    readonly int _width, _depth;
    readonly bool[] _seen;
    /// <summary>The heights <see cref="Walls"/> and <see cref="Ground"/> read: filled in here as land is seen.</summary>
    readonly float[] _walls, _ground;
    int _lookedX = int.MinValue, _lookedZ = int.MinValue;

    public KnownMap(int width, int depth)
    {
        _width = width;
        _depth = depth;
        _seen = new bool[width * depth];
        _walls = Enumerable.Repeat(UnseenHeight, width * depth).ToArray();
        _ground = (float[])_walls.Clone();
        Walls = new TileMap(width, depth, _walls);
        Ground = new TileMap(width, depth, _ground);
    }

    /// <summary>The walls, as sight and shots find them.</summary>
    public TileMap Walls { get; }
    /// <summary>The floor as the hero's feet find it.</summary>
    public TileMap Ground { get; }

    public bool IsSeen(int x, int z) => Walls.InBounds(x, z) && _seen[z * _width + x];

    /// <summary>Takes in what is on screen with the hero here. It looks again only once he has moved to another tile.</summary>
    /// <param name="walls">The real map.</param>
    /// <param name="ground">The real map as the hero walks it (<see cref="TileMap.For"/>).</param>
    public void Look(TileMap walls, TileMap ground, Vec3 hero)
    {
        if (hero.TileX == _lookedX && hero.TileZ == _lookedZ) return;
        (_lookedX, _lookedZ) = (hero.TileX, hero.TileZ);
        for (int z = 0; z < _depth; z++)
            for (int x = 0; x < _width; x++)
            {
                int i = z * _width + x;
                if (_seen[i] || !ScreenView.Shows(hero, new Vec3(x + TileMap.TileCentre, 0f, z + TileMap.TileCentre))) continue;
                _seen[i] = true;
                _walls[i] = walls.HeightAt(x, z);
                _ground[i] = ground.IsFloor(x, z) ? FloorHeight : UnseenHeight;
            }
    }
}
