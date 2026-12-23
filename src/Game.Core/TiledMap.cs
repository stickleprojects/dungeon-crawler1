using System;
using System.Collections.Generic;
using System.Globalization;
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

    /// <summary>Reads Tiled's "N", "E", "S" or "W"; null or empty gives South. Anything else is a format error.</summary>
    public static Facing Parse(string? letter) => letter switch
    {
        null or "" or "S" => Facing.South, "N" => Facing.North, "E" => Facing.East, "W" => Facing.West,
        _ => throw new FormatException($"unknown facing '{letter}' (use N, E, S or W)"),
    };
}

/// <summary>One object placed in the map's `objects` layer (hero start, chest, enemy, torch), in world units. <see cref="Type"/> is the Tiled object type.</summary>
public sealed record MapObject(string Type, Vec3 Pos, Facing Facing);

/// <summary>A loaded Tiled map: the wall grid and the objects placed in it.</summary>
public sealed record LoadedMap(TileMap Map, IReadOnlyList<MapObject> Objects)
{
    /// <summary>Builds a world setup from the placed objects: first hero_start, the first chest, every banshee. Torches are looks only.</summary>
    public WorldSetup ToSetup(ulong seed)
    {
        Vec3? hero = null, chest = null;
        var banshees = new List<Vec3>();
        foreach (var o in Objects)
            switch (o.Type)
            {
                case "hero_start": hero ??= o.Pos; break;
                case "chest": chest ??= o.Pos; break;
                case "banshee": banshees.Add(o.Pos); break;
            }
        if (hero is null) throw new FormatException("map has no hero_start object");
        return new WorldSetup(Map, seed, hero.Value, banshees, chest);
    }
}

/// <summary>
/// Reads a Tiled `.tmj` (isometric, 20 x 10 grid). Layer `walls`: each tile's `height` property in tiles, an empty cell is floor.
/// Layer `objects`: tile objects whose x and y are in tiles times the tile height (10), so world position is the value divided by 10.
/// Core has no file access: the caller passes the map text and a function that returns a tileset (.tsx) by its `source` path.
/// </summary>
public static class TiledMap
{
    const uint GidMask = 0x1FFFFFFF;   // the top bits are flip flags
    const string WallsLayer = "walls", ObjectsLayer = "objects";

    sealed record TileInfo(float Height, string? Type, Facing Facing);

    public static LoadedMap Parse(string tmj, Func<string, string> readTileset)
    {
        using var doc = JsonDocument.Parse(tmj);
        var root = doc.RootElement;
        if (Str(root, "orientation") != "isometric") throw new FormatException("map must be isometric");

        // Find the layers first and give up early on a map that cannot load.
        JsonElement? walls = null, objects = null;
        foreach (var layer in root.GetProperty("layers").EnumerateArray())
        {
            string name = Str(layer, "name"), type = Str(layer, "type");
            if (type == "tilelayer" && name == WallsLayer) walls ??= layer;
            else if (type == "objectgroup" && name == ObjectsLayer) objects ??= layer;
        }
        if (walls is not { } wallsLayer) throw new FormatException("map has no walls layer");

        int width = Int(root, "width"), depth = Int(root, "height");
        float cell = Int(root, "tileheight");
        if (cell <= 0f) throw new FormatException("tileheight must be positive");
        var data = wallsLayer.GetProperty("data");
        if (data.ValueKind != JsonValueKind.Array || data.GetArrayLength() != width * depth)
            throw new FormatException("walls layer must be a plain array of width * height cells");

        var tiles = new Dictionary<int, TileInfo>();
        foreach (var ts in root.GetProperty("tilesets").EnumerateArray())
        {
            if (!ts.TryGetProperty("source", out var src)) throw new FormatException("embedded tilesets are not supported");
            ReadTileset(Int(ts, "firstgid"), readTileset(src.GetString()!), tiles);
        }

        var heights = new float[width * depth];
        int i = 0;
        foreach (var cellEl in data.EnumerateArray())
        {
            int gid = (int)(cellEl.GetUInt32() & GidMask);
            if (gid != 0)
                heights[i] = tiles.TryGetValue(gid, out var t) ? t.Height
                    : throw new FormatException($"walls layer uses unknown tile {gid}");
            i++;
        }

        var placed = new List<MapObject>();
        if (objects is { } objectsLayer)
            foreach (var o in objectsLayer.GetProperty("objects").EnumerateArray())
            {
                int gid = o.TryGetProperty("gid", out var g) ? (int)(g.GetUInt32() & GidMask) : 0;
                tiles.TryGetValue(gid, out var info);
                string type = o.TryGetProperty("type", out var tp) && tp.GetString() is { Length: > 0 } s ? s : info?.Type ?? "";
                var facing = info?.Facing ?? Facing.South;   // the tile's default; an object's own property overrides it
                if (o.TryGetProperty("properties", out var props))
                    foreach (var p in props.EnumerateArray())
                        if (Str(p, "name") == "facing") facing = FacingExtensions.Parse(p.GetProperty("value").GetString());
                // x and y are always written by Tiled for an object (unlike the optional custom `properties`); a file without them is malformed.
                placed.Add(new MapObject(type, new Vec3(Float(o, "x") / cell, 0f, Float(o, "y") / cell), facing));
            }
        return new LoadedMap(new TileMap(width, depth, heights), placed);
    }

    static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.GetString() is { } s ? s : throw new FormatException($"missing '{name}'");
    static int Int(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.TryGetInt32(out int n) ? n : throw new FormatException($"missing or invalid '{name}'");
    static float Float(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.TryGetSingle(out float n) ? n : throw new FormatException($"missing or invalid '{name}'");

    static void ReadTileset(int firstGid, string tsx, Dictionary<int, TileInfo> tiles)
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
                else if (n == "facing") facing = FacingExtensions.Parse(v);
            }
            // Tilesets must not overlap: a second tile on the same global id would silently replace the first.
            if (!tiles.TryAdd(firstGid + id, new TileInfo(height, tile.Attribute("type")?.Value, facing)))
                throw new FormatException($"tile id {firstGid + id} is defined twice (overlapping tilesets)");
        }
    }
}
