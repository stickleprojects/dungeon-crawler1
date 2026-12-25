using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;

namespace Game.Core;

/// <summary>The way a placed object faces, on the ground: N is -z, E is +x, S is +z, W is -x.</summary>
public enum Facing { South = 0, East = 1, North = 2, West = 3 }

public static class FacingExtensions
{
    /// <summary>The ground direction (x, z) as a unit vector.</summary>
    public static (float X, float Z) Direction(this Facing f) => f switch
    {
        Facing.North => (0f, -1f), Facing.East => (1f, 0f), Facing.West => (-1f, 0f), _ => (0f, 1f),
    };

    /// <summary>Reads Tiled's "N", "E", "S" or "W"; null or empty means South. False for anything else.</summary>
    public static bool TryParse(string? letter, out Facing facing)
    {
        facing = Facing.South;
        switch (letter)
        {
            case null or "" or "S": return true;
            case "N": facing = Facing.North; return true;
            case "E": facing = Facing.East; return true;
            case "W": facing = Facing.West; return true;
            default: return false;
        }
    }
}

/// <summary>The object types the game knows (the Tiled object type, or the tile's type in the object tileset).</summary>
public static class MapObjectTypes
{
    public const string HeroStart = "hero_start", Banshee = "banshee", Chest = "chest", Torch = "torch", PatrolPoint = "patrol_point";

    /// <summary>Every type a map may place. The loader rejects any other, so a typo in Tiled fails loudly instead of the object being dropped.</summary>
    public static readonly IReadOnlyList<string> All = new[] { HeroStart, Banshee, Chest, Torch, PatrolPoint };
}

/// <summary>A map that cannot be loaded. <see cref="Property"/> names what is wrong, with a path when the name alone is not unique (for example "objects[3].x", "walls.data[12]", "tileheight").</summary>
public sealed class MapFormatException : FormatException
{
    public string Property { get; }
    public MapFormatException(string property, string reason) : base($"{property}: {reason}") => Property = property;
}

/// <summary>One object placed in the map's `objects` layer (hero start, chest, enemy, torch), in world units. <see cref="Type"/> is the Tiled object type.</summary>
public sealed record MapObject(string Type, Vec3 Pos, Facing Facing);

/// <summary>A loaded Tiled map: the wall grid and the objects placed in it.</summary>
public sealed record LoadedMap(TileMap Map, IReadOnlyList<MapObject> Objects)
{
    /// <summary>Builds a world setup from the placed objects: first hero start, every chest and every banshee (in file order). Torches are looks only.</summary>
    public WorldSetup ToSetup(ulong seed)
    {
        Vec3? hero = null;
        var chests = new List<Vec3>();
        var banshees = new List<Vec3>();
        foreach (var o in Objects)
            switch (o.Type)
            {
                case MapObjectTypes.HeroStart: hero ??= o.Pos; break;
                case MapObjectTypes.Chest: chests.Add(o.Pos); break;
                case MapObjectTypes.Banshee: banshees.Add(o.Pos); break;
            }
        if (hero is null) throw new MapFormatException("objects", $"map has no {MapObjectTypes.HeroStart} object");
        return new WorldSetup(Map, seed, hero.Value, banshees, chests);
    }

    /// <summary>Number of wall tiles (height above 0).</summary>
    public int WallTileCount
    {
        get
        {
            int n = 0;
            for (int z = 0; z < Map.Depth; z++) for (int x = 0; x < Map.Width; x++) if (!Map.IsFloor(x, z)) n++;
            return n;
        }
    }

    /// <summary>How many objects of each type, by type name (types in name order).</summary>
    public SortedDictionary<string, int> ObjectCounts()
    {
        var d = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var o in Objects) d[o.Type] = d.GetValueOrDefault(o.Type) + 1;
        return d;
    }

    /// <summary>
    /// A hash of the parsed content: size, wall heights, and each object's type, position and facing in file order.
    /// It is of the parsed result, not the file, so a re-save in Tiled that changes nothing does not change it.
    /// Used to pin the screenshot map and to record which room a stress run used.
    /// </summary>
    public ulong ContentHash()
    {
        ulong h = 14695981039346656037UL;
        void Mix(ulong v) { h ^= v; h *= 1099511628211UL; }
        void MixF(float f) => Mix((ulong)BitConverter.SingleToInt32Bits(f) & 0xFFFFFFFFUL);
        Mix((ulong)Map.Width); Mix((ulong)Map.Depth);
        for (int z = 0; z < Map.Depth; z++) for (int x = 0; x < Map.Width; x++) MixF(Map.HeightAt(x, z));
        foreach (var o in Objects)
        {
            foreach (char c in o.Type) Mix(c);
            Mix(0xFF);
            MixF(o.Pos.X); MixF(o.Pos.Y); MixF(o.Pos.Z); Mix((ulong)o.Facing);
        }
        return h;
    }
}

/// <summary>
/// Reads a Tiled `.tmj` (isometric). Layer `walls`: each tile's `height` property in tiles, an empty cell is floor.
/// Layer `objects`: tile objects whose x and y are pixels; the world position is the pixel value divided by the map's `tileheight` (see <see cref="PixelsToTiles"/>).
/// Core has no file access: the caller passes the map text and a function that returns a tileset (.tsx) by its `source` path.
/// Every rejection is a <see cref="MapFormatException"/> naming the property that is wrong.
/// </summary>
public static class TiledMap
{
    const uint GidMask = 0x1FFFFFFF;   // the top bits are flip flags
    const string WallsLayerName = "walls", ObjectsLayerName = "objects";

    sealed record TileInfo(float Height, string? Type, Facing Facing);

    /// <summary>The one place pixels become world units: Tiled stores an isometric object's position in pixels of the tile height.</summary>
    public static float PixelsToTiles(float pixels, float tileHeight) => pixels / tileHeight;

    public static LoadedMap Parse(string tmj, Func<string, string> readTileset)
    {
        using var doc = JsonDocument.Parse(tmj);
        var root = doc.RootElement;
        if (Str(root, "orientation", "orientation") != "isometric") throw new MapFormatException("orientation", "map must be isometric");

        // Find the layers first and give up early on a map that cannot load.
        var wallsLayer = FindLayer(root, "tilelayer", WallsLayerName) ?? throw new MapFormatException("walls", "map has no walls layer");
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
                heights[i] = tiles.TryGetValue(gid, out var t) ? t.Height
                    : throw new MapFormatException($"walls.data[{i}]", $"unknown tile {gid}");
            i++;
        }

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
                var facing = info?.Facing ?? Facing.South;   // the tile's default; an object's own property overrides it
                if (o.TryGetProperty("properties", out var props))
                    foreach (var p in props.EnumerateArray())
                        if (Str(p, "name", at + ".properties") == "facing")
                            facing = FacingExtensions.TryParse(p.GetProperty("value").GetString(), out var f) ? f
                                : throw new MapFormatException(at + ".properties.facing", "use N, E, S or W");
                // x and y are always written by Tiled for an object (unlike the optional custom `properties`); a file without them is malformed.
                placed.Add(new MapObject(type, new Vec3(PixelsToTiles(Float(o, "x", at + ".x"), tileHeight), 0f, PixelsToTiles(Float(o, "y", at + ".y"), tileHeight)), facing));
            }
        }
        return new LoadedMap(new TileMap(width, depth, heights), placed);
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
            foreach (var p in tile.Element("properties")?.Elements("property") ?? Array.Empty<XElement>())
            {
                string? n = p.Attribute("name")?.Value, v = p.Attribute("value")?.Value;
                if (n == "height" && v != null) height = float.Parse(v, CultureInfo.InvariantCulture);
                else if (n == "facing" && !FacingExtensions.TryParse(v, out facing))
                    throw new MapFormatException($"{at}.tile[{id}].facing", "use N, E, S or W");
            }
            // Tilesets must not overlap: a second tile on the same global id would silently replace the first.
            if (!tiles.TryAdd(firstGid + id, new TileInfo(height, tile.Attribute("type")?.Value, facing)))
                throw new MapFormatException($"{at}.tile[{id}]", $"global tile id {firstGid + id} is defined twice (overlapping tilesets)");
        }
    }
}
