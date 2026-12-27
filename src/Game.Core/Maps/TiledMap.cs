using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using Game.Core.Entities;

namespace Game.Core.Maps;

/// <summary>
/// Reads a Tiled `.tmj` (isometric). Layer `walls`: each tile's `height` property in tiles, an empty cell is floor.
/// Layer `terrain` (optional): floor tiles with a `blocker` property (`fire`, `chasm` or `water`) and, for the client, a `style` naming
/// their look; an empty cell is plain floor.
/// Layer `objects`: tile objects whose x and y are pixels; the world position is the pixel value divided by the map's `tileheight` (see <see cref="PixelsToTiles"/>).
/// The map property <see cref="AllowedMonstersProperty"/> (text, names separated by commas) lists the monsters the level may place;
/// a map without it allows whatever it places.
/// Core has no file access: the caller passes the map text and a function that returns a tileset (.tsx) by its `source` path.
/// Every rejection is a <see cref="MapFormatException"/> naming the property that is wrong.
/// </summary>
public static class TiledMap
{
    const uint GidMask = 0x1FFFFFFF;   // the top bits are flip flags
    const string WallsLayerName = "walls";
    public const string TerrainLayerName = "terrain";
    public const string BlockerProperty = "blocker";
    public const string StyleProperty = "style";
    public const string FireBlocker = "fire";
    public const string ChasmBlocker = "chasm";
    public const string WaterBlocker = "water";
    public const string ObjectsLayerName = "objects";
    public const string AllowedMonstersProperty = "allowed_monsters";
    /// <summary>What a <see cref="MapFormatException"/> about that property names.</summary>
    public const string AllowedMonstersPath = "properties." + AllowedMonstersProperty;
    const char MonsterSeparator = ',';

    /// <summary><see cref="Blocker"/> is <see cref="Blocker.None"/> for a tile that does not belong in the terrain layer.</summary>
    sealed record TileInfo(float Height, string? Type, Facing Facing, Blocker Blocker, string? Style);

    /// <summary>The one place pixels become world units: Tiled stores an isometric object's position in pixels of the tile height.</summary>
    public static float PixelsToTiles(float pixels, float tileHeight) => pixels / tileHeight;

    public static LoadedMap Parse(string tmj, Func<string, string> readTileset)
    {
        using var doc = JsonDocument.Parse(tmj);
        var root = doc.RootElement;
        if (Str(root, "orientation", "orientation") != "isometric") throw new MapFormatException("orientation", "map must be isometric");

        // Find the layers first and give up early on a map that cannot load.
        var wallsLayer = FindLayer(root, "tilelayer", WallsLayerName) ?? throw new MapFormatException("walls", "map has no walls layer");
        var terrainLayer = FindLayer(root, "tilelayer", TerrainLayerName);   // optional
        var objectsLayer = FindLayer(root, "objectgroup", ObjectsLayerName);   // optional

        int width = Int(root, "width", "width"), depth = Int(root, "height", "height");
        int tileHeight = Int(root, "tileheight", "tileheight");
        if (tileHeight <= 0) throw new MapFormatException("tileheight", "must be positive");
        var data = wallsLayer.TryGetProperty("data", out var d) ? d : default;
        if (data.ValueKind != JsonValueKind.Array || data.GetArrayLength() != width * depth)
            throw new MapFormatException("walls.data", "must be a plain array of width * height cells");

        var tiles = new Dictionary<int, TileInfo>();
        int tsIndex = 0;
        foreach (var ts in root.GetProperty("tilesets").EnumerateArray())
        {
            string at = $"tilesets[{tsIndex}]";
            if (!ts.TryGetProperty("source", out var src)) throw new MapFormatException(at + ".source", "embedded tilesets are not supported");
            ReadTileset(Int(ts, "firstgid", at + ".firstgid"), readTileset(src.GetString()!), tiles, at);
            tsIndex++;
        }

        var heights = new float[width * depth];
        int i = 0;
        foreach (var cellEl in data.EnumerateArray())
        {
            int gid = (int)(cellEl.GetUInt32() & GidMask);
            if (gid != 0)
            {
                var tile = tiles.TryGetValue(gid, out var t) ? t : throw new MapFormatException($"walls.data[{i}]", $"unknown tile {gid}");
                if (tile.Blocker != Blocker.None) throw new MapFormatException($"walls.data[{i}]", $"tile {gid} belongs in the {TerrainLayerName} layer");
                heights[i] = tile.Height;
            }
            i++;
        }

        var blockers = new Blocker[width * depth];
        var styled = new List<StyledTile>();
        if (terrainLayer.HasValue) ReadTerrain(terrainLayer.Value, tiles, heights, width, blockers, styled);
        var map = new TileMap(width, depth, heights, blockers);

        var allowed = AllowedMonsters(root);
        var placed = new List<MapObject>();
        if (objectsLayer.HasValue)
        {
            int n = 0;
            foreach (var o in objectsLayer.Value.GetProperty("objects").EnumerateArray())
            {
                string at = $"objects[{n++}]";
                int gid = o.TryGetProperty("gid", out var g) ? (int)(g.GetUInt32() & GidMask) : 0;
                tiles.TryGetValue(gid, out var info);
                string typeField = o.TryGetProperty("type", out var tp) ? tp.GetString() ?? "" : "";
                string type = typeField.Length > 0 ? typeField : info?.Type ?? "";
                if (type.Length == 0) throw new MapFormatException(at + ".type", "object has no type (no type field, and its tile has none)");
                if (!MapObjectTypes.All.Contains(type)) throw new MapFormatException(at + ".type", $"unknown object type '{type}' (expected one of {string.Join(", ", MapObjectTypes.All)})");
                if (allowed != null && TypeTables.TryEnemyNamed(type, out var monster) && !allowed.Contains(monster))
                    throw new MapFormatException(at + ".type", $"'{type}' is not in the map's {AllowedMonstersProperty} list");
                var facing = info?.Facing ?? Facing.South;   // the tile's default; an object's own property overrides it
                if (o.TryGetProperty("properties", out var props))
                    foreach (var p in props.EnumerateArray())
                        if (Str(p, "name", at + ".properties") == "facing")
                            facing = FacingExtensions.TryParse(p.GetProperty("value").GetString(), out var f) ? f
                                : throw new MapFormatException(at + ".properties.facing", "use N, E, S or W");
                // x and y are always written by Tiled for an object (unlike the optional custom `properties`); a file without them is malformed.
                var position = new Vec3(PixelsToTiles(Float(o, "x", at + ".x"), tileHeight), 0f, PixelsToTiles(Float(o, "y", at + ".y"), tileHeight));
                CheckNotBarred(type, position, map, at);
                placed.Add(new MapObject(type, position, facing));
            }
        }
        return new LoadedMap(map, placed) { AllowedMonsters = allowed?.Order().ToList(), StyledTiles = styled };
    }

    static void ReadTerrain(JsonElement layer, Dictionary<int, TileInfo> tiles, float[] heights, int width, Blocker[] blockers, List<StyledTile> styled)
    {
        string dataPath = TerrainLayerName + ".data";
        var data = layer.TryGetProperty("data", out var d) ? d : default;
        if (data.ValueKind != JsonValueKind.Array || data.GetArrayLength() != heights.Length)
            throw new MapFormatException(dataPath, "must be a plain array of width * height cells");
        int i = 0;
        foreach (var cell in data.EnumerateArray())
        {
            int gid = (int)(cell.GetUInt32() & GidMask);
            string at = $"{dataPath}[{i}]";
            if (gid != 0)
            {
                if (!tiles.TryGetValue(gid, out var tile)) throw new MapFormatException(at, $"unknown tile {gid}");
                if (tile.Blocker == Blocker.None) throw new MapFormatException(at, $"tile {gid} has no {BlockerProperty} property");
                if (heights[i] > 0f) throw new MapFormatException(at, "a wall stands on this tile");
                blockers[i] = tile.Blocker;
                if (tile.Style != null) styled.Add(new StyledTile(i % width, i / width, tile.Style, at));
            }
            i++;
        }
    }

    /// <summary>Nothing may be placed on a tile it cannot cross. Torches hang on walls, so they are not bodies.</summary>
    static void CheckNotBarred(string type, Vec3 position, TileMap map, string at)
    {
        if (type == MapObjectTypes.Torch) return;
        var crossed = TypeTables.TryEnemyNamed(type, out var kind) ? Crossing.CrossedBy(TypeTables.ShapeOf(kind).Traits) : Blocker.None;
        var barrier = map.BlockerAt(position.TileX, position.TileZ) & ~crossed;
        if (barrier != Blocker.None) throw new MapFormatException(at, $"a {type} cannot stand on a {barrier.ToString().ToLowerInvariant()} tile");
    }

    /// <summary>The kinds the map's property lists; null when the map has no such property.</summary>
    static HashSet<EntityKind>? AllowedMonsters(JsonElement root)
    {
        if (!root.TryGetProperty("properties", out var properties)) return null;
        foreach (var property in properties.EnumerateArray())
        {
            if (Str(property, "name", "properties") != AllowedMonstersProperty) continue;
            var allowed = new HashSet<EntityKind>();
            foreach (string name in Str(property, "value", AllowedMonstersPath).Split(MonsterSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                allowed.Add(TypeTables.TryEnemyNamed(name, out var kind) ? kind
                    : throw new MapFormatException(AllowedMonstersPath, $"'{name}' is not a monster (expected one of {string.Join(", ", TypeTables.AllEnemies.Select(enemy => enemy.Name))})"));
            return allowed;
        }
        return null;
    }

    static JsonElement? FindLayer(JsonElement root, string type, string name)
    {
        foreach (var layer in root.GetProperty("layers").EnumerateArray())
            if (layer.TryGetProperty("type", out var t) && t.GetString() == type && layer.TryGetProperty("name", out var n) && n.GetString() == name)
                return layer;
        return null;
    }

    static string Str(JsonElement e, string name, string path) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : throw new MapFormatException(path, "missing or not text");
    static int Int(JsonElement e, string name, string path) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int n) ? n : throw new MapFormatException(path, "missing or not a whole number");
    static float Float(JsonElement e, string name, string path) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetSingle(out float n) ? n : throw new MapFormatException(path, "missing or not a number");

    static void ReadTileset(int firstGid, string tsx, Dictionary<int, TileInfo> tiles, string at)
    {
        var xml = XDocument.Parse(tsx);
        foreach (var tile in xml.Root!.Elements("tile"))
        {
            int id = int.Parse(tile.Attribute("id")!.Value, CultureInfo.InvariantCulture);
            float height = 0f;
            var facing = Facing.South;
            var blocker = Blocker.None;
            string? style = null;
            foreach (var p in tile.Element("properties")?.Elements("property") ?? Array.Empty<XElement>())
            {
                string? n = p.Attribute("name")?.Value, v = p.Attribute("value")?.Value;
                if (n == "height" && v != null) height = float.Parse(v, CultureInfo.InvariantCulture);
                else if (n == "facing" && !FacingExtensions.TryParse(v, out facing))
                    throw new MapFormatException($"{at}.tile[{id}].facing", "use N, E, S or W");
                else if (n == BlockerProperty)
                    blocker = v switch
                    {
                        FireBlocker => Blocker.Fire,
                        ChasmBlocker => Blocker.Chasm,
                        WaterBlocker => Blocker.Water,
                        _ => throw new MapFormatException($"{at}.tile[{id}].{BlockerProperty}", $"'{v}' is not one of {FireBlocker}, {ChasmBlocker}, {WaterBlocker}"),
                    };
                else if (n == StyleProperty) style = v;
            }
            // Tilesets must not overlap: a second tile on the same global id would silently replace the first.
            if (!tiles.TryAdd(firstGid + id, new TileInfo(height, tile.Attribute("type")?.Value, facing, blocker, style)))
                throw new MapFormatException($"{at}.tile[{id}]", $"global tile id {firstGid + id} is defined twice (overlapping tilesets)");
        }
    }
}
