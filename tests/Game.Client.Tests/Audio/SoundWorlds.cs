using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;

namespace Game.Client.Tests.Audio;

/// <summary>A long open room with the hero near one end, one banshee and one Warden, and events at chosen distances from him.</summary>
static class SoundWorlds
{
    const int Side = 40;
    public static readonly Vec3 Hero = new(20.5f, 0f, 20.5f);
    const float MonsterDistanceUnits = 9f;

    public static World Create()
    {
        var rows = Enumerable.Repeat(new string('.', Side), Side).ToArray();
        var enemies = new List<EnemyPlacement>
        {
            new(EntityKind.Banshee, new Vec3(Hero.X + MonsterDistanceUnits, 0f, Hero.Z)),
            new(EntityKind.HollowWarden, new Vec3(Hero.X - MonsterDistanceUnits, 0f, Hero.Z)),
        };
        return new World(new WorldSetup(TileMap.FromRows(rows), 1, Hero, enemies, new List<Vec3>(), TestBalance.Shipped));
    }

    public static EntityId IdOf(World world, EntityKind kind) => world.Entities.First(entity => entity.Kind == kind).Id;

    /// <summary>A point this far from the hero, to the right of him on the screen (negative: to the left).</summary>
    public static Vec3 ScreenRight(float units)
    {
        float step = units / System.MathF.Sqrt(2f);
        return new Vec3(Hero.X + step, 0f, Hero.Z - step);
    }

    public static WorldEvent Event(EventKind kind, EntityId entityId, Vec3 pos, int tick = 1) => new(tick, kind, entityId, null, pos, 0);
}
