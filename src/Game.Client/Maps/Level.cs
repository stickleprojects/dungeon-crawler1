using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using Game.Core;
using Game.Client.Diagnostics.Stress;
using Game.Client.Rendering.Looks;
using Game.Core.Balancing;
using Game.Core.Maps;
using static Game.Client.Rendering.Scene.SceneMetrics;

namespace Game.Client.Maps;

/// <summary>
/// The fixed part of a loaded map: what was placed in it and what never changes during a run. It holds no entities; those live in a
/// <see cref="World"/> built from <see cref="Setup"/>.
/// </summary>
public sealed class Level
{
    readonly LoadedMap _map;

    public Level(string fileName, LoadedMap map)
    {
        FileName = fileName;
        _map = map;
        Torches = ObjectsOfType(MapObjectTypes.Torch).Select(TorchOf).ToArray();
        Terrain = new LevelTerrain(map.Map, map.StyledTiles);
        Looks = LevelLooks.For(map.MonsterKinds, map.AllowedMonsters == null ? TiledMap.ObjectsLayerName : TiledMap.AllowedMonstersPath, fileName);
    }

    /// <summary>Loads a level by name, or a map file by path (see <see cref="Rooms.Load(string, IFileSystem, ILevelFiles)"/>).</summary>
    public static Level Load(string fileName, IFileSystem fs, ILevelFiles levels) => new(fileName, Rooms.Load(fileName, fs, levels));

    /// <summary>The name the map was loaded by.</summary>
    public string FileName { get; }

    public TileMap Map => _map.Map;

    public IReadOnlyList<Torch> Torches { get; }

    /// <summary>What the terrain tiles look like.</summary>
    public LevelTerrain Terrain { get; }

    /// <summary>The characters the level shows.</summary>
    public LevelLooks Looks { get; }

    /// <summary>The centre of each torch's tile, on the floor plane.</summary>
    public (float X, float Z)[] TorchCentres => Torches.Select(torch => (torch.TileX + TileCentreUnits, torch.TileZ + TileCentreUnits)).ToArray();

    /// <summary>The placed objects of one of the <see cref="MapObjectTypes"/>, in file order.</summary>
    public IReadOnlyList<MapObject> ObjectsOfType(string type) => _map.Objects.Where(mapObject => mapObject.Type == type).ToList();

    /// <summary>The enemies of any type placed on the map, in file order.</summary>
    public IReadOnlyList<MapObject> Enemies => _map.Enemies.ToList();

    /// <summary>Where the first object of the type is; throws when the map has none.</summary>
    public Vec3 PositionOf(string type) => _map.Objects.FirstOrDefault(mapObject => mapObject.Type == type)?.Pos
        ?? throw new MapFormatException("objects", $"map '{FileName}' has no {type} object");

    /// <summary>What a new world starts from.</summary>
    public WorldSetup Setup(ulong seed, Balance balance) => _map.ToSetup(seed, balance);

    /// <summary>What the map rules find wrong with this level (see <see cref="MapValidator"/>).</summary>
    public IReadOnlyList<MapFinding> Findings() => MapValidator.Validate(_map);

    /// <summary>The map's descriptive keys for a results line (see <see cref="StressInfo.MapKeys"/>).</summary>
    public string Keys() => StressInfo.MapKeys(FileName, _map);

    public ulong ContentHash() => _map.ContentHash();

    static Torch TorchOf(MapObject torchObject)
    {
        var direction = torchObject.Facing.Direction();
        return new Torch((int)MathF.Floor(torchObject.Pos.X), (int)MathF.Floor(torchObject.Pos.Z), direction.X, direction.Z);
    }
}
