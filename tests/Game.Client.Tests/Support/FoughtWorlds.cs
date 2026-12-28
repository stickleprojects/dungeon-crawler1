using Game.Core.Tests.Support;
using System;
using Game.Core;
using Game.Core.Entities;

namespace Game.Client.Tests.Support;

/// <summary>Worlds in which the hero has fought: only Core can set an entity's state, so the fight is played.</summary>
internal static class FoughtWorlds
{
    /// <summary>Enemies of these kinds (entity ids from 1) in reach of the hero, who has just hit the last one once.</summary>
    public static World HeroHits(params EntityKind[] kinds)
    {
        var placements = new EnemyPlacement[kinds.Length];
        for (int i = 0; i < kinds.Length; i++) placements[i] = new EnemyPlacement(kinds[i], new Vec3(3.7f, 0f, 1.5f + i * 1.2f));
        var world = new World(new WorldSetup(Game.Core.Maps.TileMap.FromRows(new[] { "........", "........", "........", "........" }),
            1, new Vec3(2.7f, 0f, 1.8f), placements, Array.Empty<Vec3>(), TestBalance.Shipped));
        var target = world.Entities[kinds.Length];
        world.Submit(new Attack(target.Id));
        for (int i = 0; i < GameConfig.TickRate && target.LastHitTick < 0; i++) world.Tick();
        return target.LastHitTick >= 0 ? world : throw new InvalidOperationException($"the hero did not reach the {target.Kind}");
    }
}
