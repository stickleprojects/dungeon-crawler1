using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Entities;

namespace Game.Core.Maps;

/// <summary>One object placed in the map's `objects` layer (hero start, chest, enemy, torch), in world units. <see cref="Type"/> is the Tiled object type.</summary>
public sealed record MapObject(string Type, Vec3 Pos, Facing Facing);

/// <summary>A loaded Tiled map: the wall grid and the objects placed in it.</summary>
public sealed record LoadedMap(TileMap Map, IReadOnlyList<MapObject> Objects)
{
    /// <summary>The terrain tiles that name a style, in map order.</summary>
    public IReadOnlyList<StyledTile> StyledTiles { get; init; } = [];

    /// <summary>The monster kinds the map's property lists, in <see cref="EntityKind"/> order; null when it has no such property.</summary>
    public IReadOnlyList<EntityKind>? AllowedMonsters { get; init; }

    /// <summary>The monster kinds the level can show, in <see cref="EntityKind"/> order: those it allows, or without a list those it places.</summary>
    public IReadOnlyList<EntityKind> MonsterKinds => AllowedMonsters
        ?? Objects.SelectMany(o => TypeTables.TryEnemyNamed(o.Type, out var kind) ? [kind] : Array.Empty<EntityKind>()).Distinct().Order().ToList();

    /// <summary>
    /// Builds a world setup from the placed objects: first hero start, every chest and the enemies that turn up (<see cref="SpawnRoll"/>,
    /// by the balance's difficulty and the seed), in file order. Torches are looks only.
    /// </summary>
    public WorldSetup ToSetup(ulong seed, Balance balance)
    {
        CheckNotBarred(balance);
        Vec3? hero = null;
        var chests = new List<Vec3>();
        var enemies = new List<EnemyPlacement>();
        foreach (var o in Objects)
            switch (o.Type)
            {
                case MapObjectTypes.HeroStart: hero ??= o.Pos; break;
                case MapObjectTypes.Chest: chests.Add(o.Pos); break;
                default:
                    if (TypeTables.TryEnemyNamed(o.Type, out var kind)) enemies.Add(new EnemyPlacement(kind, o.Pos));
                    break;
            }
        if (hero is null) throw new MapFormatException("objects", $"map has no {MapObjectTypes.HeroStart} object");
        return new WorldSetup(Map, seed, hero.Value, SpawnRoll.Choose(enemies, balance.SpawnPercent, seed), chests, balance);
    }

    /// <summary>
    /// Nothing may be placed on a tile it cannot cross, spawned or not. It is checked here, not at load, because what crosses what is
    /// the balance's. Torches hang on walls, so they are not bodies.
    /// </summary>
    void CheckNotBarred(Balance balance)
    {
        for (int i = 0; i < Objects.Count; i++)
        {
            var o = Objects[i];
            if (o.Type == MapObjectTypes.Torch) continue;
            var crossed = TypeTables.TryEnemyNamed(o.Type, out var kind) ? balance.CrossedBy(kind)
                : o.Type == MapObjectTypes.HeroStart ? balance.CrossedBy(EntityKind.Hero)
                : Blocker.None;
            var barrier = Map.BlockerAt(o.Pos.TileX, o.Pos.TileZ) & ~crossed;
            if (barrier != Blocker.None) throw new MapFormatException($"objects[{i}]", $"a {o.Type} cannot stand on a {barrier.ToString().ToLowerInvariant()} tile");
        }
    }

    /// <summary>The placed objects that are enemies of any type, in file order.</summary>
    public IEnumerable<MapObject> Enemies => Objects.Where(o => TypeTables.TryEnemyNamed(o.Type, out _));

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
        var hash = new Fnv1a();
        void Mix(ulong v) => hash.Mix(v);
        void MixF(float f) => hash.Mix(f);
        Mix((ulong)Map.Width); Mix((ulong)Map.Depth);
        for (int z = 0; z < Map.Depth; z++) for (int x = 0; x < Map.Width; x++) MixF(Map.HeightAt(x, z));
        // Only the blocked tiles, so a map without any hashes as it did before there were such tiles.
        for (int z = 0; z < Map.Depth; z++)
            for (int x = 0; x < Map.Width; x++)
                if (Map.BlockerAt(x, z) != Blocker.None) { Mix((ulong)x); Mix((ulong)z); Mix((ulong)Map.BlockerAt(x, z)); }
        foreach (var o in Objects)
        {
            foreach (char c in o.Type) Mix(c);
            Mix(0xFF);
            MixF(o.Pos.X); MixF(o.Pos.Y); MixF(o.Pos.Z); Mix((ulong)o.Facing);
        }
        return hash.Value;
    }
}
