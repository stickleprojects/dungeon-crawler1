using System.Collections.Generic;
using System.Linq;
using Game.Client.Rendering.Looks;
using Game.Core;
using Game.Core.Maps;

namespace Game.Client.Maps;

/// <summary>The look of each tile with terrain of a level, parsed from the style names as it loads. Each must have one, or it would hinder unseen.</summary>
public sealed class LevelTerrain
{
    readonly Dictionary<(int X, int Z), TerrainLook> _looks = new();

    /// <summary>A level with no terrain.</summary>
    public static LevelTerrain None { get; } = new(TileMap.FromRows("."), []);

    public LevelTerrain(TileMap map, IReadOnlyList<StyledTile> styled)
    {
        foreach (var tile in styled)
        {
            var look = TerrainStyles.Named(tile.Style, tile.Property);
            if (look.Terrain != map.TerrainAt(tile.X, tile.Z))
                throw new MapFormatException(tile.Property, $"{TiledMap.StyleProperty} '{tile.Style}' is not a look for a {map.TerrainAt(tile.X, tile.Z).Word()} tile");
            _looks[(tile.X, tile.Z)] = look;
        }
        var unseen = Enumerable.Range(0, map.Width * map.Depth).Select(i => (X: i % map.Width, Z: i / map.Width))
            .FirstOrDefault(at => map.TerrainAt(at.X, at.Z) != TerrainType.Open && !_looks.ContainsKey(at), (X: -1, Z: -1));
        if (unseen.X >= 0)
            throw new MapFormatException($"{TiledMap.TerrainLayerName}.data[{unseen.Z * map.Width + unseen.X}]", $"the terrain tile has no {TiledMap.StyleProperty}, so it could not be seen");
    }

    /// <summary>The look of a tile; null for plain floor and walls.</summary>
    public TerrainLook? LookAt(int x, int z) => _looks.GetValueOrDefault((x, z));
}
