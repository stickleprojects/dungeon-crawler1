using Game.Client.Rendering;
using Game.Core;
using Game.Core.Entities;
using Xunit;

namespace Game.Client.Tests.Rendering;

/// <summary>Which enemy the health bar at the top right is for.</summary>
public class HudEnemyTests
{
    [Fact]
    public void BeforeAnyIsHurtItIsTheFirstEnemy()
    {
        var world = new World(new WorldSetup(Game.Core.Maps.TileMap.FromRows(new[] { "........" }), 1, new Vec3(0.5f, 0f, 0.5f),
            new[] { new EnemyPlacement(EntityKind.Banshee, new Vec3(3.5f, 0f, 0.5f)), new EnemyPlacement(EntityKind.HollowWarden, new Vec3(6.5f, 0f, 0.5f)) },
            System.Array.Empty<Vec3>()));

        Assert.Equal(EntityKind.Banshee, Hud.EnemyShown(world.Entities)!.Kind);
    }

    // Breaks if the bar stays on the first enemy while the hero fights another.
    [Fact]
    public void ItIsTheEnemyHurtLast()
    {
        var world = FoughtWorlds.HeroHits(EntityKind.Banshee, EntityKind.HollowWarden);

        Assert.Equal(EntityKind.HollowWarden, Hud.EnemyShown(world.Entities)!.Kind);
    }
}
