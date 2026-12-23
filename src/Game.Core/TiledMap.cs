using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;

namespace Game.Core;

/// <summary>A torch placed in a map: its tile and the map direction it faces (N is -z, S is +z, E is +x, W is -x).</summary>
public readonly record struct TorchSpawn(int TileX, int TileZ, char Facing)
{
    /// <summary>The facing as a direction on the map (x, z).</summary>
    public (float X, float Z) Dir => Facing switch { 'N' => (0f, -1f), 'E' => (1f, 0f), 'W' => (-1f, 0f), _ => (0f, 1f) };
}

/// <summary>What a Tiled map holds: the walls, where things start. Positions are in world units.</summary>
public sealed record LoadedMap(TileMap Map, Vec3 HeroStart, IReadOnlyList<Vec3> Banshees, Vec3? Chest, IReadOnlyList<TorchSpawn> Torches)
{
    public WorldSetup ToSetup(ulong seed, int maxBanshees = int.MaxValue)
    {
        var b = new List<Vec3>();
        foreach (var p in Banshees) if (b.Count < maxBanshees) b.Add(p);
        return new WorldSetup(Map, seed, HeroStart, b, Chest);
    }
}

/// <summary>
/// Reads a Tiled <c>.tmj</c> (see tools/tiled/README.md). Tile layer <c>walls</c>: wall height from each tile's <c>height</c> property, empty = floor.
/// Object layer <c>objects</c>: <c>hero_start</c>, <c>banshee</c>, <c>chest</c>, <c>torch</c>; x and y are tiles times the grid height (10).
/// The map file can be the only source: when a tileset's .tsx is not given, the wall heights come from the known dungeon-tiles ids.
/// </summary>
public static class TiledMapLoader
{
    const uint GidMask = 0x1FFFFFFF;
    const float ObjectUnit = 10f;

    // Heights of dungeon-tiles.tsx by tile id (tools/tiled/tileset.json); ids are stable.
    static readonly float[] DungeonTileHeights = { 0f, 0f, 0f, 0f, 0.5f, 1f, 2f, 3f, 6f };

    /// <param name="json">The .tmj text.</param>
    /// <param name="readTileset">Gives the text of an external tileset by its <c>source</c> (for example "dungeon-tiles.tsx"), or null if not available.</param>
    public static LoadedMap Parse(string json, Func<string, string?>? readTileset = null)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        int width = root.GetProperty("width").GetInt32(), depth = root.GetProperty("height").GetInt32();
        if (width <= 0 || depth <= 0) throw new FormatException("map has no size");

        var tilesets = ReadTilesets(root, readTileset);
        var heights = new float[width * depth];
        Vec3? hero = null, chest = null;
        var banshees = new List<Vec3>();
        var torches = new List<TorchSpawn>();

        foreach (var layer in root.GetProperty("layers").EnumerateArray())
        {
            string name = layer.GetProperty("name").GetString() ?? "";
            string type = layer.GetProperty("type").GetString() ?? "";
            if (name == "walls" && type == "tilelayer")
            {
                var data = layer.GetProperty("data");
                if (data.ValueKind != JsonValueKind.Array || data.GetArrayLength() != heights.Length)
                    throw new FormatException("walls layer must be a width * height array (not encoded)");
                int i = 0;
                foreach (var cell in data.EnumerateArray())
                    heights[i++] = HeightOf(tilesets, cell.GetUInt32() & GidMask);
            }
            else if (name == "objects" && type == "objectgroup")
            {
                foreach (var o in layer.GetProperty("objects").EnumerateArray())
                {
                    string kind = StringOr(o, "type", "") is { Length: > 0 } t ? t : StringOr(o, "class", "") is { Length: > 0 } c ? c : StringOr(o, "name", "");
                    float x = o.GetProperty("x").GetSingle() / ObjectUnit, z = o.GetProperty("y").GetSingle() / ObjectUnit;
                    switch (kind)
                    {
                        case "hero_start": hero = new Vec3(x, 0, z); break;
                        case "banshee": banshees.Add(new Vec3(x, 0, z)); break;
                        case "chest": chest = new Vec3(x, 0, z); break;
                        case "torch":
                            string f = Property(o, "facing") ?? "S";
                            torches.Add(new TorchSpawn((int)MathF.Floor(x), (int)MathF.Floor(z), f.Length > 0 && "NESW".Contains(f[0]) ? f[0] : 'S'));
                            break;
                    }
                }
            }
        }
        return new LoadedMap(new TileMap(width, depth, heights), hero ?? throw new FormatException("map has no hero_start object"), banshees, chest, torches);
    }

    /// <summary>Reads a .tmj file; external tilesets are looked for next to it.</summary>
    public static LoadedMap Load(string path)
    {
        string dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path)) ?? ".";
        return Parse(System.IO.File.ReadAllText(path), src =>
        {
            string p = System.IO.Path.Combine(dir, src);
            return System.IO.File.Exists(p) ? System.IO.File.ReadAllText(p) : null;
        });
    }

    sealed record Tileset(int FirstGid, string Source, Dictionary<int, float> Heights);

    static List<Tileset> ReadTilesets(JsonElement root, Func<string, string?>? readTileset)
    {
        var list = new List<Tileset>();
        if (!root.TryGetProperty("tilesets", out var sets)) return list;
        foreach (var s in sets.EnumerateArray())
        {
            int first = s.GetProperty("firstgid").GetInt32();
            string source = StringOr(s, "source", "");
            var heights = new Dictionary<int, float>();
            if (s.TryGetProperty("tiles", out var tiles))   // embedded tileset
                foreach (var t in tiles.EnumerateArray())
                    if (Property(t, "height") is { } h) heights[t.GetProperty("id").GetInt32()] = ParseFloat(h);
            if (source.Length > 0 && readTileset?.Invoke(source) is { } tsx)
            {
                foreach (var t in XDocument.Parse(tsx).Root!.Elements("tile"))
                    foreach (var p in t.Element("properties")?.Elements("property") ?? Array.Empty<XElement>())
                        if ((string?)p.Attribute("name") == "height" && (string?)p.Attribute("value") is { } v)
                            heights[(int)t.Attribute("id")!] = ParseFloat(v);
            }
            list.Add(new Tileset(first, source, heights));
        }
        return list;
    }

    static float HeightOf(List<Tileset> sets, uint gid)
    {
        if (gid == 0) return 0f;
        Tileset? ts = null;
        foreach (var s in sets) if (s.FirstGid <= gid && (ts == null || s.FirstGid > ts.FirstGid)) ts = s;
        if (ts == null) throw new FormatException($"tile {gid} belongs to no tileset");
        int id = (int)gid - ts.FirstGid;
        if (ts.Heights.TryGetValue(id, out var h)) return h;
        if (ts.Source.Contains("dungeon-tiles") && id < DungeonTileHeights.Length) return DungeonTileHeights[id];
        throw new FormatException($"cannot tell the height of tile {gid}: its tileset '{ts.Source}' was not found");
    }

    static string StringOr(JsonElement e, string name, string fallback) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? fallback : fallback;

    /// <summary>A custom property of a Tiled element (a tile or an object), as text; null if absent.</summary>
    static string? Property(JsonElement e, string name)
    {
        if (!e.TryGetProperty("properties", out var props) || props.ValueKind != JsonValueKind.Array) return null;
        foreach (var p in props.EnumerateArray())
            if (StringOr(p, "name", "") == name && p.TryGetProperty("value", out var v))
                return v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetRawText();
        return null;
    }

    static float ParseFloat(string s) => float.Parse(s, CultureInfo.InvariantCulture);
}
