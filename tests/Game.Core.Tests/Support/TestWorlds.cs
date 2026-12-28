using System;
using System.Linq;
using Game.Core.Entities;
using System.Collections.Generic;
using Game.Core.Maps;

namespace Game.Core.Tests.Support;

/// <summary>Small helpers to build maps and worlds for tests.</summary>
internal static class TestWorlds
{
    /// <summary>A map from text rows: '.' floor, 'l' low wall 0.5, 'm' wall 1.0, '#' wall 2.0, 'H' high wall 3.0.</summary>
    public static TileMap Map(params string[] rows) => TileMap.FromRows(rows);

    public static string[] OpenRoom(int width, int depth)
    {
        var rows = new string[depth];
        for (int z = 0; z < depth; z++) rows[z] = new string('.', width);
        return rows;
    }

    public static World World(TileMap map, Vec3 hero, ulong seed = 1, IEnumerable<Vec3>? banshees = null, IEnumerable<Vec3>? chests = null)
        => new World(new WorldSetup(map, seed, hero, (banshees ?? []).Select(p => new EnemyPlacement(EntityKind.Banshee, p)).ToList(), chests ?? new List<Vec3>(), TestBalance.Shipped));

    /// <summary>Ticks the world, and returns what happened in those ticks.</summary>
    public static List<WorldEvent> Run(World w, int ticks)
    {
        var events = new List<WorldEvent>();
        for (int i = 0; i < ticks; i++) { w.Tick(); events.AddRange(w.DrainEvents()); }
        return events;
    }

    /// <summary>Ticks the world, stopping after the tick on which <paramref name="until"/> first holds, and returns how many ticks ran. It leaves the events for the test to drain.</summary>
    public static int Advance(World w, int ticks, Func<World, bool>? until = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            w.Tick();
            if (until != null && until(w)) return i + 1;
        }
        return ticks;
    }
}
