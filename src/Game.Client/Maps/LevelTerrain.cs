using System.Collections.Generic;
using System.Linq;
using Game.Client.Rendering;
using Game.Core.Maps;

namespace Game.Client.Maps;

/// <summary>The look of each blocked tile of a level, parsed from the style names as it loads. Every blocked tile must have one, or it would bar the way unseen.</summary>
public sealed class LevelTerrain
{
    readonly Dictionary<(int X, int Z), TerrainLook> _looks = new();

    /// <summary>A level with no blocked tile.</summary>
    public static LevelTerrain None { get; } = new(TileMap.FromRows("."), []);

    public LevelTerrain(TileMap map, IReadOnlyList<StyledTile> styled)
    {
        foreach (var tile in styled)
        {
            var look = TerrainStyles.Named(tile.Style, tile.Property);
            if (look.Blocker != map.BlockerAt(tile.X, tile.Z))
                throw new MapFormatException(tile.Property, $"{TiledMap.StyleProperty} '{tile.Style}' is not a look for a {map.BlockerAt(tile.X, tile.Z).ToString().ToLowerInvariant()} tile");
            _looks[(tile.X, tile.Z)] = look;
        }
        var unseen = Enumerable.Range(0, map.Width * map.Depth).Select(i => (X: i % map.Width, Z: i / map.Width))
            .FirstOrDefault(at => map.BlockerAt(at.X, at.Z) != Blocker.None && !_looks.ContainsKey(at), (X: -1, Z: -1));
        if (unseen.X >= 0)
            throw new MapFormatException($"{TiledMap.TerrainLayerName}.data[{unseen.Z * map.Width + unseen.X}]", $"the blocked tile has no {TiledMap.StyleProperty}, so it could not be seen");
    }

    /// <summary>The look of a tile; null for plain floor and walls.</summary>
    public TerrainLook? LookAt(int x, int z) => _looks.GetValueOrDefault((x, z));
}
