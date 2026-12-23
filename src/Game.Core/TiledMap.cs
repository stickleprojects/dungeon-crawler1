using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;

namespace Game.Core;

/// <summary>One object from the map's `objects` layer, in world units. <see cref="Type"/> is the Tiled object type (hero_start, banshee, chest, torch).</summary>
public sealed record MapSpawn(string Type, Vec3 Pos, string? Facing);

/// <summary>A loaded Tiled map: the wall grid and the spawns.</summary>
public sealed record LoadedMap(TileMap Map, IReadOnlyList<MapSpawn> Spawns)
{
    /// <summary>Builds a world setup from the spawns: first hero_start, the first chest, every banshee. Torches are looks only.</summary>
    public WorldSetup ToSetup(ulong seed)
    {
        Vec3? hero = null, chest = null;
        var banshees = new List<Vec3>();
        foreach (var s in Spawns)
            switch (s.Type)
            {
                case "hero_start": hero ??= s.Pos; break;
                case "chest": chest ??= s.Pos; break;
                case "banshee": banshees.Add(s.Pos); break;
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

    sealed record TileInfo(float Height, string? Type, string? Facing);

    public static LoadedMap Parse(string tmj, Func<string, string> readTileset)
    {
        using var doc = JsonDocument.Parse(tmj);
        var root = doc.RootElement;
        if (root.GetProperty("orientation").GetString() != "isometric") throw new FormatException("map must be isometric");
        int width = root.GetProperty("width").GetInt32(), depth = root.GetProperty("height").GetInt32();
        float cell = root.GetProperty("tileheight").GetInt32();
        if (cell <= 0f) throw new FormatException("tileheight must be positive");

        var tiles = new Dictionary<int, TileInfo>();
        foreach (var ts in root.GetProperty("tilesets").EnumerateArray())
        {
            int first = ts.GetProperty("firstgid").GetInt32();
            if (!ts.TryGetProperty("source", out var src)) throw new FormatException("embedded tilesets are not supported");
            ReadTileset(first, readTileset(src.GetString()!), tiles);
        }

        var heights = new float[width * depth];
        var spawns = new List<MapSpawn>();
        bool sawWalls = false;
        foreach (var layer in root.GetProperty("layers").EnumerateArray())
        {
            string name = layer.GetProperty("name").GetString() ?? "";
            string type = layer.GetProperty("type").GetString() ?? "";
            if (type == "tilelayer" && name == WallsLayer)
            {
                sawWalls = true;
                var data = layer.GetProperty("data");
                if (data.ValueKind != JsonValueKind.Array || data.GetArrayLength() != width * depth)
                    throw new FormatException("walls layer must be a plain array of width * height cells");
                int i = 0;
                foreach (var cellEl in data.EnumerateArray())
                {
                    int gid = (int)(cellEl.GetUInt32() & GidMask);
                    if (gid != 0)
                        heights[i] = tiles.TryGetValue(gid, out var t) ? t.Height
                            : throw new FormatException($"walls layer uses unknown tile {gid}");
                    i++;
                }
            }
            else if (type == "objectgroup" && name == ObjectsLayer)
            {
                foreach (var o in layer.GetProperty("objects").EnumerateArray())
                {
                    int gid = o.TryGetProperty("gid", out var g) ? (int)(g.GetUInt32() & GidMask) : 0;
                    tiles.TryGetValue(gid, out var info);
                    string otype = o.TryGetProperty("type", out var tp) && tp.GetString() is { Length: > 0 } s ? s : info?.Type ?? "";
                    string? facing = info?.Facing;
                    if (o.TryGetProperty("properties", out var props))
                        foreach (var p in props.EnumerateArray())
                            if (p.GetProperty("name").GetString() == "facing") facing = p.GetProperty("value").GetString();
                    float x = o.GetProperty("x").GetSingle() / cell, z = o.GetProperty("y").GetSingle() / cell;
                    spawns.Add(new MapSpawn(otype, new Vec3(x, 0f, z), facing));
                }
            }
        }
        if (!sawWalls) throw new FormatException("map has no walls layer");
        return new LoadedMap(new TileMap(width, depth, heights), spawns);
    }

    static void ReadTileset(int firstGid, string tsx, Dictionary<int, TileInfo> tiles)
    {
        var xml = XDocument.Parse(tsx);
        foreach (var tile in xml.Root!.Elements("tile"))
        {
            int id = int.Parse(tile.Attribute("id")!.Value, CultureInfo.InvariantCulture);
            float height = 0f;
            string? facing = null;
            foreach (var p in tile.Element("properties")?.Elements("property") ?? Array.Empty<XElement>())
            {
                string? n = p.Attribute("name")?.Value, v = p.Attribute("value")?.Value;
                if (n == "height" && v != null) height = float.Parse(v, CultureInfo.InvariantCulture);
                else if (n == "facing") facing = v;
            }
            tiles[firstGid + id] = new TileInfo(height, tile.Attribute("type")?.Value, facing);
        }
    }
}
