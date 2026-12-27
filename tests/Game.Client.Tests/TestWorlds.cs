using Game.Core.Tests;
using System.Linq;
using Game.Core.Entities;
using Game.Core.Items;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Maps;

namespace Game.Client.Tests;

/// <summary>Small Core worlds for the tests of the classes that hold a world. Built through the Core API, never from a map asset.</summary>
static class TestWorlds
{
    /// <summary>Tiles on a side of the open room; big enough that a test can pick a hero start and a target well inside it.</summary>
    public const int RoomSize = 14;
    /// <summary>Tiles kept clear of the wall when a test picks a start position.</summary>
    public const int RoomMargin = 3;
    const string LavaLetter = "~"; // what TileMap.FromRows reads as fire

    /// <summary>An open room (all floor) with the hero at <paramref name="hero"/>, and no banshees or chests unless given.</summary>
    /// <param name="lava">A point whose tile is lava, which the hero cannot enter; null for none.</param>
    /// <param name="swordOnly">The hero has no fire staff.</param>
    /// <param name="staffChest">The place in <paramref name="chests"/> of one that gives <paramref name="gift"/>.</param>
    public static World OpenRoom(Vec3 hero, ulong seed, IEnumerable<Vec3>? banshees = null, IEnumerable<Vec3>? chests = null, int? goalChest = null,
        bool swordOnly = false, int? staffChest = null, ChestContents gift = ChestContents.FireStaff, Vec3? lava = null)
    {
        var rows = new string[RoomSize];
        for (int z = 0; z < RoomSize; z++) rows[z] = new string('.', RoomSize);
        if (lava.HasValue) rows[lava.Value.TileZ] = rows[lava.Value.TileZ].Remove(lava.Value.TileX, 1).Insert(lava.Value.TileX, LavaLetter);
        return new World(new WorldSetup(TileMap.FromRows(rows), seed, hero, (banshees ?? []).Select(p => new EnemyPlacement(EntityKind.Banshee, p)).ToList(), chests ?? new List<Vec3>(), TestBalance.Shipped)
        {
            GoalChest = goalChest,
            SwordOnly = swordOnly,
            ChestGifts = staffChest is int place ? new Dictionary<int, ChestContents> { [place] = gift } : new Dictionary<int, ChestContents>(),
        });
    }
}
