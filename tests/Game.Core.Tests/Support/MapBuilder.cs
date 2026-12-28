using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Game.Core.Maps;
using Xunit.Abstractions;

namespace Game.Core.Tests.Support;

/// <summary>
/// Builds small Tiled maps for loader tests, so a test says what it needs (a wall, a torch facing west) and never a gid.
/// The tileset is described once, written as a .tsx laid out like the real ones (one element per line), and gids are looked up by name.
/// Object positions are given as tile coordinates; the builder writes the pixels from <see cref="TileHeight"/>.
/// Values a test does not care about are generated: the tileset's first gid and the order of its tiles are random (but valid), so a test
/// only passes if the loader finds things by type name and not by a gid or a position in the list. The seed is written to the test output
/// (shown when a test fails); set the environment variable TEST_SEED to replay it.
/// </summary>
internal sealed class MapBuilder
{
    public const int TileHeight = 10;
    public const float WallHeight = 2.5f;
    public const string WallTile = "wall";
    public const string FireTile = "fire_tile", ChasmTile = "chasm_tile", WaterTile = "water_tile", MudTile = "mud_tile", StyledFireTile = "styled_fire_tile";
    public const string AnyStyle = "any_style";
    public int Seed { get; }
    /// <summary>The gid of the first tile: any valid value will do for these tests.</summary>
    int FirstGid { get; }
    /// <summary>A cell value no tileset defines (just past the last gid of the test tileset).</summary>
    public uint UnknownGid => (uint)(FirstGid + Tiles.Count);

    /// <summary>One tile of the test tileset. <see cref="Facing"/> is the raw letter, so a test can put a bad one in.</summary>
    public sealed record TileDef(string Name, float? Height = null, string? Facing = null, string? Terrain = null, string? Style = null);

    public List<TileDef> Tiles { get; }

    public const int Width = 3, Depth = 3;
    readonly List<uint> _walls = new();
    readonly Dictionary<(int X, int Z), uint> _terrain = new();
    readonly List<JsonObject> _objects = new();
    readonly List<JsonObject> _extraTilesets = new();

    public MapBuilder(ITestOutputHelper output)
    {
        string? fromEnv = Environment.GetEnvironmentVariable("TEST_SEED");
        Seed = fromEnv != null ? int.Parse(fromEnv) : Random.Shared.Next();
        output.WriteLine($"MapBuilder seed {Seed} (set TEST_SEED={Seed} to replay)");
        var rng = new Random(Seed);
        FirstGid = rng.Next(1, 1000);
        Tiles = new List<TileDef>
        {
            new(MapObjectTypes.HeroStart),
            new(WallTile, Height: WallHeight),
            new(MapObjectTypes.Torch, Facing: "W"),
            new(MapObjectTypes.Chest),
            new(FireTile, Terrain: "fire"),
            new(ChasmTile, Terrain: "chasm"),
            new(WaterTile, Terrain: "water"),
            new(MudTile, Terrain: "mud"),
            new(StyledFireTile, Terrain: "fire", Style: AnyStyle),
        }.OrderBy(_ => rng.Next()).ToList();   // any order: nothing may depend on a tile's place in the tileset
        _walls.AddRange(Enumerable.Repeat(0u, Width * Depth));
    }

    public uint Gid(string tileName) => (uint)(FirstGid + Tiles.FindIndex(t => t.Name == tileName));

    /// <summary>Puts a wall tile (or any gid, for flip-flag tests) in a cell.</summary>
    public MapBuilder Cell(int x, int z, uint gid) { _walls[z * Width + x] = gid; return this; }
    public MapBuilder Wall(int x, int z) => Cell(x, z, Gid(WallTile));

    /// <summary>Puts a tile in the terrain layer; the layer is only written when a tile was put in it.</summary>
    public MapBuilder Terrain(int x, int z, string tileName) { _terrain[(x, z)] = Gid(tileName); return this; }

    /// <summary>Adds an object by type name alone, for a type the test tileset has no tile of (an enemy).</summary>
    public MapBuilder Placed(string type, int tileX, int tileZ) =>
        RawObject(new JsonObject { ["type"] = type, ["x"] = tileX * TileHeight, ["y"] = tileZ * TileHeight });

    /// <summary>Adds an object of this type (a tile name) at a tile position. <paramref name="facing"/> is written as the object's own `facing` property.</summary>
    public MapBuilder Object(string type, int tileX = 1, int tileZ = 1, string? facing = null, bool writeTypeField = true)
    {
        var o = new JsonObject
        {
            ["id"] = _objects.Count + 1,
            ["name"] = type,
            ["type"] = type,
            ["gid"] = Gid(type),
            ["x"] = tileX * TileHeight,
            ["y"] = tileZ * TileHeight,
        };
        if (!writeTypeField) o.Remove("type");   // the type then comes from the tile alone
        if (facing != null) o["properties"] = new JsonArray(new JsonObject { ["name"] = "facing", ["type"] = "string", ["value"] = facing });
        _objects.Add(o);
        return this;
    }

    /// <summary>Adds an object exactly as given (pixel positions, missing fields and so on).</summary>
    public MapBuilder RawObject(JsonObject o) { _objects.Add(o); return this; }

    /// <summary>Lists the same tileset again at another first gid, so the two overlap.</summary>
    public MapBuilder WithOverlappingTileset() { _extraTilesets.Add(new JsonObject { ["firstgid"] = FirstGid + 1, ["source"] = "tiles.tsx" }); return this; }

    /// <summary>The tileset as .tsx text, like the files in data/levels.</summary>
    public string Tsx()
    {
        var set = new XElement("tileset", new XAttribute("version", "1.10"), new XAttribute("name", "test"));
        for (int id = 0; id < Tiles.Count; id++)
        {
            var t = Tiles[id];
            var tile = new XElement("tile", new XAttribute("id", id), new XAttribute("type", t.Name));
            var props = new List<XElement>();
            if (t.Height.HasValue) props.Add(new XElement("property", new XAttribute("name", "height"), new XAttribute("type", "float"), new XAttribute("value", t.Height.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            if (t.Facing != null) props.Add(new XElement("property", new XAttribute("name", "facing"), new XAttribute("type", "string"), new XAttribute("value", t.Facing)));
            if (t.Terrain != null) props.Add(new XElement("property", new XAttribute("name", TiledMap.TerrainProperty), new XAttribute("type", "string"), new XAttribute("value", t.Terrain)));
            if (t.Style != null) props.Add(new XElement("property", new XAttribute("name", TiledMap.StyleProperty), new XAttribute("type", "string"), new XAttribute("value", t.Style)));
            if (props.Count > 0) tile.Add(new XElement("properties", props));
            set.Add(tile);
        }
        return set.ToString();
    }

    /// <summary>The map as JSON. Tests change it (`map["tileheight"] = 0`) before parsing to build a broken map.</summary>
    public JsonObject Json()
    {
        var tilesets = new JsonArray(new JsonObject { ["firstgid"] = FirstGid, ["source"] = "tiles.tsx" });
        foreach (var t in _extraTilesets) tilesets.Add(t.DeepClone());
        var map = new JsonObject
        {
            ["orientation"] = "isometric",
            ["width"] = Width,
            ["height"] = Depth,
            ["tilewidth"] = 2 * TileHeight,
            ["tileheight"] = TileHeight,
            ["tilesets"] = tilesets,
            ["layers"] = new JsonArray(
                new JsonObject { ["name"] = "walls", ["type"] = "tilelayer", ["data"] = new JsonArray(_walls.Select(w => (JsonNode)JsonValue.Create(w)).ToArray()) },
                new JsonObject { ["name"] = "objects", ["type"] = "objectgroup", ["objects"] = new JsonArray(_objects.Select(o => (JsonNode)o.DeepClone()).ToArray()) }),
        };
        if (_terrain.Count > 0)
        {
            var cells = Enumerable.Range(0, Width * Depth).Select(i => (JsonNode)JsonValue.Create(_terrain.GetValueOrDefault((i % Width, i / Width))));
            ((JsonArray)map["layers"]!).Add(new JsonObject { ["name"] = TiledMap.TerrainLayerName, ["type"] = "tilelayer", ["data"] = new JsonArray(cells.ToArray()) });
        }
        return map;
    }

    public LoadedMap Load() => Parse(Json());
    public LoadedMap Parse(JsonObject map) => TiledMap.Parse(map.ToJsonString(), _ => Tsx());

    /// <summary>Removes the layer with this name from the map JSON.</summary>
    public static void RemoveLayer(JsonObject map, string name)
    {
        var layers = (JsonArray)map["layers"]!;
        layers.Remove(layers.First(l => (string?)l!["name"] == name));
    }
}
