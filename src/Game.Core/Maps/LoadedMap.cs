using System;
using System.Collections.Generic;

namespace Game.Core.Maps;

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
