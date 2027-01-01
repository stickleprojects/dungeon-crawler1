using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Items;

namespace Game.Core.Maps;

/// <summary>One object placed in the map's `objects` layer (hero start, chest, enemy, torch), in world units. <see cref="Type"/> is the Tiled object type.</summary>
public sealed record MapObject(string Type, Vec3 Pos, Facing Facing)
{
    /// <summary>A chest that wins the level when the hero opens it.</summary>
    public bool Goal { get; init; }

    /// <summary>The difficulties a monster can be there on; all of them unless the map says otherwise (see <see cref="SpawnRoll"/>).</summary>
    public DifficultySet AllowedDifficulties { get; init; } = DifficultySet.All;

    /// <summary>A monster that is there on every difficulty it is allowed on, whatever the chance (see <see cref="SpawnRoll"/>).</summary>
    public bool Always { get; init; }

    /// <summary>A hero start where he has no fire staff yet.</summary>
    public bool SwordOnly { get; init; }

    /// <summary>What a chest gives when opened.</summary>
    public ChestContents Gives { get; init; }
}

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
        MapObject? hero = null;
        var gifts = new Dictionary<int, ChestContents>();
        var chests = new List<Vec3>();
        int? goalChest = null;
        var enemies = new List<EnemyPlacement>();
        foreach (var o in Objects)
            switch (o.Type)
            {
                case MapObjectTypes.HeroStart: hero ??= o; break;
                case MapObjectTypes.Chest:
                    if (o.Goal) goalChest = chests.Count;
                    if (o.Gives != ChestContents.HealingPotion) gifts[chests.Count] = o.Gives;
                    chests.Add(o.Pos);
                    break;
                default:
                    if (TypeTables.TryEnemyNamed(o.Type, out var kind)) enemies.Add(new EnemyPlacement(kind, o.Pos, o.Always, o.AllowedDifficulties));
                    break;
            }
        if (hero is null) throw new MapFormatException("objects", $"map has no {MapObjectTypes.HeroStart} object");
        return new WorldSetup(Map, seed, hero.Pos, SpawnRoll.Choose(enemies, balance.SpawnPercent, balance.Difficulty, seed), chests, balance)
        {
            GoalChest = goalChest,
            ChestGifts = gifts,
            SwordOnly = hero.SwordOnly,
        };
    }

    /// <summary>
    /// Nothing may be placed on a tile it cannot enter, spawned or not; a chest or a patrol point, on one the hero cannot enter. It is
    /// checked here, not at load, because what hinders whom is the balance's. Torches hang on walls, so they are not bodies.
    /// </summary>
    void CheckNotBarred(Balance balance)
    {
        for (int i = 0; i < Objects.Count; i++)
        {
            var o = Objects[i];
            if (o.Type == MapObjectTypes.Torch) continue;
            var creature = TypeTables.TryEnemyNamed(o.Type, out var kind) ? kind : EntityKind.Hero;
            var terrain = Map.TerrainAt(o.Pos.TileX, o.Pos.TileZ);
            if (balance.HindrancesOf(creature).Bars(terrain))
                throw new MapFormatException($"objects[{i}]", $"a {o.Type} cannot stand on a {terrain.Name()} tile");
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

    /// <summary>Mixed into <see cref="ContentHash"/> after an object that has the mark, so a map without marks hashes as it did before there were any.</summary>
    const ulong GoalHashMark = 1, AlwaysHashMark = 2, SwordOnlyHashMark = 3, GivesHashMark = 4, AllowedDifficultiesHashMark = 5;

    /// <summary>
    /// A hash of the parsed content: size, wall heights, and each object's type, position, facing and marks in file order.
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
        // Only the tiles with terrain, so a map without any hashes as it did before there were such tiles.
        for (int z = 0; z < Map.Depth; z++)
            for (int x = 0; x < Map.Width; x++)
                if (Map.TerrainAt(x, z) != TerrainType.Open) { Mix((ulong)x); Mix((ulong)z); Mix((ulong)Map.TerrainAt(x, z)); }
        foreach (var o in Objects)
        {
            foreach (char c in o.Type) Mix(c);
            Mix(0xFF);
            MixF(o.Pos.X); MixF(o.Pos.Y); MixF(o.Pos.Z); Mix((ulong)o.Facing);
            if (o.Goal) Mix(GoalHashMark);
            if (o.Always) Mix(AlwaysHashMark);
            if (o.SwordOnly) Mix(SwordOnlyHashMark);
            if (o.Gives != ChestContents.HealingPotion) { Mix(GivesHashMark); Mix((ulong)o.Gives); }
            if (o.AllowedDifficulties != DifficultySet.All) { Mix(AllowedDifficultiesHashMark); Mix((ulong)o.AllowedDifficulties); }
        }
        return hash.Value;
    }
}
