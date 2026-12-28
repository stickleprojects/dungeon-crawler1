using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;

namespace Game.Bots.Tests;

/// <summary>Small inline maps and worlds. '.' is floor, 'm' a low wall a ball clears from farther back, 'H' a wall nothing clears.</summary>
internal static class Arena
{
    public static Balance Balance => TestBalance.Shipped;

    /// <summary>An open room with no walls.</summary>
    public static TileMap Open(int width, int depth) => TileMap.FromRows(Enumerable.Repeat(new string('.', width), depth).ToArray());

    /// <summary>The middle of a tile.</summary>
    public static Vec3 At(int x, int z) => new(x + TileMap.TileCentre, 0f, z + TileMap.TileCentre);

    public static EnemyPlacement Banshee(int x, int z) => new(EntityKind.Banshee, At(x, z));
    public static EnemyPlacement Coffer(int x, int z) => new(EntityKind.GnashingCoffer, At(x, z));

    public static WorldSetup Setup(TileMap map, Vec3 hero, IEnumerable<EnemyPlacement>? enemies = null, IEnumerable<Vec3>? chests = null,
        int? goal = null, bool swordOnly = false, ulong seed = 1) =>
        new(map, seed, hero, (enemies ?? []).ToList(), (chests ?? []).ToList(), Balance) { GoalChest = goal, SwordOnly = swordOnly };
}
