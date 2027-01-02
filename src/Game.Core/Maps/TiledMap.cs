using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Items;

namespace Game.Core.Maps;

/// <summary>
/// Reads a Tiled `.tmj` (isometric). Layer `walls`: each tile's `height` property in tiles, an empty cell is floor.
/// Layer `terrain` (optional): floor tiles with a `terrain` property (`fire`, `chasm`, `water` or `mud`) and, for the client, a `style` naming
/// their look; an empty cell is plain floor.
/// Layer `objects`: tile objects whose x and y are pixels; the world position is the pixel value divided by the map's `tileheight` (see <see cref="PixelsToTiles"/>).
/// The map property <see cref="AllowedMonstersProperty"/> (text, names separated by commas) lists the monsters the level may place;
/// a map without it allows whatever it places.
/// An object's properties: <c>facing</c>; <see cref="GoalProperty"/> on one chest at most; <see cref="GivesProperty"/> on a chest (a name of
/// <see cref="ChestContentsNames"/>); <see cref="AlwaysProperty"/> on a monster; <see cref="MonsterDifficultiesProperty"/> on a monster (text,
/// difficulty words separated by commas; without it, every difficulty); <see cref="SwordOnlyProperty"/> on the hero start.
/// The hero can have one fire staff, so a chest may give it only to a hero start that is sword only, and only one chest may.
/// Core has no file access: the caller passes the map text and a function that returns a tileset (.tsx) by its `source` path.
/// Every rejection is a <see cref="MapFormatException"/> naming the property that is wrong.
/// </summary>
public static class TiledMap
{
    const uint GidMask = 0x1FFFFFFF;   // the top bits are flip flags
    const string WallsLayerName = "walls";
    public const string TerrainLayerName = "terrain";
    public const string TerrainProperty = "terrain";
    public const string StyleProperty = "style";
    public const string ObjectsLayerName = "objects";
    public const string AllowedMonstersProperty = "allowed_monsters";
    /// <summary>The object properties (true or false) that mark the chest that wins the level and a monster that is always there.</summary>
    public const string GoalProperty = "goal", AlwaysProperty = "always";
    /// <summary>The difficulties a monster can be there on (text).</summary>
    public const string MonsterDifficultiesProperty = "difficulties";
    /// <summary>What a chest gives (text), and that the hero starts without the fire staff (true or false).</summary>
    public const string GivesProperty = "gives", SwordOnlyProperty = "sword_only";
    /// <summary>What a <see cref="MapFormatException"/> about that property names.</summary>
    public const string AllowedMonstersPath = "properties." + AllowedMonstersProperty;
    const char ListSeparator = ',';
    /// <summary>The number Tiled writes in a cell with no tile; no tile has it.</summary>
    static readonly GlobalTileId _emptyCell = GlobalTileId.From(0);

    /// <summary><see cref="Terrain"/> is <see cref="TerrainType.Open"/> for a tile that does not belong in the terrain layer.</summary>
    sealed record TileInfo(float Height, string? Type, Facing Facing, TerrainType Terrain, string? Style);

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

        var tiles = new Dictionary<GlobalTileId, TileInfo>();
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
            var gid = Gid(cellEl, $"walls.data[{i}]");
            if (gid != _emptyCell)
            {
                var tile = tiles.TryGetValue(gid, out var t) ? t : throw new MapFormatException($"walls.data[{i}]", $"unknown tile {gid}");
                if (tile.Terrain != TerrainType.Open) throw new MapFormatException($"walls.data[{i}]", $"tile {gid} belongs in the {TerrainLayerName} layer");
                heights[i] = tile.Height;
            }
            i++;
        }

        var terrain = new TerrainType[width * depth];
        var styled = new List<StyledTile>();
        if (terrainLayer.HasValue) ReadTerrain(terrainLayer.Value, tiles, heights, width, terrain, styled);
        var map = new TileMap(width, depth, heights, terrain);

        var allowed = AllowedMonsters(root);
        var placed = new List<MapObject>();
        if (objectsLayer.HasValue)
        {
            int n = 0;
            bool hasGoal = false;
            foreach (var o in objectsLayer.Value.GetProperty("objects").EnumerateArray())
            {
                string at = $"objects[{n++}]";
                var gid = o.TryGetProperty("gid", out var g) ? Gid(g, at + ".gid") : _emptyCell;
                tiles.TryGetValue(gid, out var info);
                string typeField = o.TryGetProperty("type", out var tp) ? tp.GetString() ?? "" : "";
                string type = typeField.Length > 0 ? typeField : info?.Type ?? "";
                if (type.Length == 0) throw new MapFormatException(at + ".type", "object has no type (no type field, and its tile has none)");
                if (!MapObjectTypes.All.Contains(type)) throw new MapFormatException(at + ".type", $"unknown object type '{type}' (expected one of {string.Join(", ", MapObjectTypes.All)})");
                if (allowed != null && TypeTables.TryEnemyNamed(type, out var monster) && !allowed.Contains(monster))
                    throw new MapFormatException(at + ".type", $"'{type}' is not in the map's {AllowedMonstersProperty} list");
                var facing = info?.Facing ?? Facing.South;   // the tile's default; an object's own property overrides it
                bool goal = false, always = false, swordOnly = false;
                var gives = ChestContents.HealingPotion;
                var difficulties = DifficultySet.All;
                if (o.TryGetProperty("properties", out var props))
                    foreach (var p in props.EnumerateArray())
                        switch (Str(p, "name", at + ".properties"))
                        {
                            case "facing":
                                facing = FacingExtensions.TryParse(p.GetProperty("value").GetString(), out var f) ? f
                                    : throw new MapFormatException(at + ".properties.facing", "use N, E, S or W");
                                break;
                            case GoalProperty:
                                string goalAt = $"{at}.properties.{GoalProperty}";
                                if (type != MapObjectTypes.Chest) throw new MapFormatException(goalAt, $"only a {MapObjectTypes.Chest} can be the goal, not a {type}");
                                goal = Bool(p, goalAt);
                                if (goal && hasGoal) throw new MapFormatException(goalAt, $"a map has one goal {MapObjectTypes.Chest}; this is the second");
                                hasGoal |= goal;
                                break;
                            case AlwaysProperty:
                                string alwaysAt = $"{at}.properties.{AlwaysProperty}";
                                if (!TypeTables.TryEnemyNamed(type, out _)) throw new MapFormatException(alwaysAt, $"only a monster can be always there, not a {type}");
                                always = Bool(p, alwaysAt);
                                break;
                            case MonsterDifficultiesProperty:
                                string difficultiesAt = $"{at}.properties.{MonsterDifficultiesProperty}";
                                if (!TypeTables.TryEnemyNamed(type, out _)) throw new MapFormatException(difficultiesAt, $"only a monster is limited to difficulties, not a {type}");
                                difficulties = ParseDifficulties(p, difficultiesAt);
                                break;
                            case GivesProperty:
                                string givesAt = $"{at}.properties.{GivesProperty}";
                                if (type != MapObjectTypes.Chest) throw new MapFormatException(givesAt, $"only a {MapObjectTypes.Chest} gives something, not a {type}");
                                gives = Contents(p, givesAt);
                                break;
                            case SwordOnlyProperty:
                                string swordOnlyAt = $"{at}.properties.{SwordOnlyProperty}";
                                if (type != MapObjectTypes.HeroStart) throw new MapFormatException(swordOnlyAt, $"only a {MapObjectTypes.HeroStart} can be sword only, not a {type}");
                                swordOnly = Bool(p, swordOnlyAt);
                                break;
                            default:
                                break; // a property Core does not read
                        }
                // x and y are always written by Tiled for an object (unlike the optional custom `properties`); a file without them is malformed.
                var position = new Vec3(PixelsToTiles(Float(o, "x", at + ".x"), tileHeight), 0f, PixelsToTiles(Float(o, "y", at + ".y"), tileHeight));
                placed.Add(new MapObject(type, position, facing) { Goal = goal, Always = always, Gives = gives, SwordOnly = swordOnly, AllowedDifficulties = difficulties });
            }
        }
        CheckOneFireStaff(placed);
        return new LoadedMap(map, placed) { AllowedMonsters = allowed?.Order().ToList(), StyledTiles = styled };
    }

    /// <summary>A chest must not give the fire staff to a hero who can have it already, from his start or from another chest.</summary>
    static void CheckOneFireStaff(List<MapObject> placed)
    {
        int start = placed.FindIndex(o => o.Type == MapObjectTypes.HeroStart);   // the first is the one played (LoadedMap.ToSetup)
        string? source = start >= 0 && !placed[start].SwordOnly ? $"starts with it (objects[{start}] is not {SwordOnlyProperty})" : null;
        for (int i = 0; i < placed.Count; i++)
        {
            if (placed[i].Gives != ChestContents.FireStaff) continue;
            if (source != null) throw new MapFormatException($"objects[{i}].properties.{GivesProperty}", $"a second {ItemNames.FireStaff}: the hero {source}");
            source = $"can get it from objects[{i}]";
        }
    }

    static void ReadTerrain(JsonElement layer, Dictionary<GlobalTileId, TileInfo> tiles, float[] heights, int width, TerrainType[] terrain, List<StyledTile> styled)
    {
        string dataPath = TerrainLayerName + ".data";
        var data = layer.TryGetProperty("data", out var d) ? d : default;
        if (data.ValueKind != JsonValueKind.Array || data.GetArrayLength() != heights.Length)
            throw new MapFormatException(dataPath, "must be a plain array of width * height cells");
        int i = 0;
        foreach (var cell in data.EnumerateArray())
        {
            string at = $"{dataPath}[{i}]";
            var gid = Gid(cell, at);
            if (gid != _emptyCell)
            {
                if (!tiles.TryGetValue(gid, out var tile)) throw new MapFormatException(at, $"unknown tile {gid}");
                if (tile.Terrain == TerrainType.Open) throw new MapFormatException(at, $"tile {gid} has no {TerrainProperty} property");
                if (heights[i] > 0f) throw new MapFormatException(at, "a wall stands on this tile");
                terrain[i] = tile.Terrain;
                if (tile.Style != null) styled.Add(new StyledTile(i % width, i / width, tile.Style, at));
            }
            i++;
        }
    }

    /// <summary>The kinds the map's property lists; null when the map has no such property.</summary>
    static HashSet<EntityKind>? AllowedMonsters(JsonElement root)
    {
        if (!root.TryGetProperty("properties", out var properties)) return null;
        foreach (var property in properties.EnumerateArray())
        {
            if (Str(property, "name", "properties") != AllowedMonstersProperty) continue;
            var allowed = new HashSet<EntityKind>();
            foreach (string name in Str(property, "value", AllowedMonstersPath).Split(ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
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

    static DifficultySet ParseDifficulties(JsonElement property, string path)
    {
        var set = default(DifficultySet);
        foreach (string word in Str(property, "value", path).Split(ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            set |= Difficulties.TryParse(word, out var difficulty) ? difficulty.ToSet()
                : throw new MapFormatException(path, $"'{word}' is not {Difficulties.Choices}");
        return set != default ? set : throw new MapFormatException(path, $"names no difficulty (expected {Difficulties.Choices})");
    }

    static ChestContents Contents(JsonElement property, string path)
    {
        string name = Str(property, "value", path);
        return ChestContentsNames.All.TryGetValue(name, out var contents) ? contents
            : throw new MapFormatException(path, $"'{name}' is not one of {string.Join(", ", ChestContentsNames.All.Keys)}");
    }

    /// <summary>A cell's or an object's tile number, without its flip flags.</summary>
    static GlobalTileId Gid(JsonElement value, string path) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetUInt32(out uint gid) ? GlobalTileId.From((int)(gid & GidMask))
            : throw new MapFormatException(path, $"'{value.GetRawText()}' is not a tile number");

    static int TileId(XElement tile, string at)
    {
        string? text = tile.Attribute("id")?.Value;
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? id
            : throw new MapFormatException($"{at}.tile.id", $"'{text}' is not a tile id");
    }

    /// <summary>A tile's wall height in units: 0 (floor) or more.</summary>
    static float WallHeight(string? text, string path) =>
        float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float height) && float.IsFinite(height) && height >= 0f ? height
            : throw new MapFormatException(path, $"'{text}' is not a height of 0 or more");

    static bool Bool(JsonElement property, string path) =>
        property.TryGetProperty("value", out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : throw new MapFormatException(path, "missing or not true or false");
    static string Str(JsonElement e, string name, string path) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : throw new MapFormatException(path, "missing or not text");
    static int Int(JsonElement e, string name, string path) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int n) ? n : throw new MapFormatException(path, "missing or not a whole number");
    static float Float(JsonElement e, string name, string path) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetSingle(out float n) ? n : throw new MapFormatException(path, "missing or not a number");

    static TerrainType TerrainNamed(string? word, string property) => TerrainTypes.TryParse(word, out var terrain) ? terrain
        : throw new MapFormatException(property, $"'{word}' is not one of {TerrainTypes.Choices}");

    static void ReadTileset(int firstGid, string tsx, Dictionary<GlobalTileId, TileInfo> tiles, string at)
    {
        var xml = XDocument.Parse(tsx);
        foreach (var tile in xml.Root!.Elements("tile"))
        {
            int id = TileId(tile, at);
            float height = 0f;
            var facing = Facing.South;
            var terrain = TerrainType.Open;
            string? style = null;
            foreach (var p in tile.Element("properties")?.Elements("property") ?? Array.Empty<XElement>())
            {
                string? n = p.Attribute("name")?.Value, v = p.Attribute("value")?.Value;
                if (n == "height") height = WallHeight(v, $"{at}.tile[{id}].height");
                else if (n == "facing" && !FacingExtensions.TryParse(v, out facing))
                    throw new MapFormatException($"{at}.tile[{id}].facing", "use N, E, S or W");
                else if (n == TerrainProperty) terrain = TerrainNamed(v, $"{at}.tile[{id}].{TerrainProperty}");
                else if (n == StyleProperty) style = v;
            }
            // Tilesets must not overlap: a second tile on the same global id would silently replace the first.
            var globalId = GlobalTileId.From(firstGid + id);
            if (!tiles.TryAdd(globalId, new TileInfo(height, tile.Attribute("type")?.Value, facing, terrain, style)))
                throw new MapFormatException($"{at}.tile[{id}]", $"global tile id {globalId} is defined twice (overlapping tilesets)");
        }
    }
}
