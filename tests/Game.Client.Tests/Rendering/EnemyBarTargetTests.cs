using Game.Core.Tests;
using System;
using Game.Client.Rendering;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Client.Tests.Rendering;

/// <summary>Which enemy the health bar at the top right is for.</summary>
public class EnemyBarTargetTests
{
    const float RowZ = 0.5f, HeroX = 0.5f;
    /// <summary>Longer than every distance used here.</summary>
    static readonly string _open = new('.', 16);

    static EnemyPlacement At(EntityKind kind, float distance) => new(kind, new Vec3(HeroX + distance, 0f, RowZ));

    static World WorldOf(string row, params EnemyPlacement[] enemies) =>
        new(new WorldSetup(TileMap.FromRows(new[] { row }), 1, new Vec3(HeroX, 0f, RowZ), enemies, Array.Empty<Vec3>(), TestBalance.Shipped));

    // Breaks if a monster the hero stands next to goes unnamed before the first blow.
    [Fact]
    public void AnEnemyNearAndInSightIsNamed()
    {
        var world = WorldOf(_open, At(EntityKind.Banshee, EnemyBarTarget.NearRange - 0.1f));

        Assert.Equal(EntityKind.Banshee, EnemyBarTarget.Pick(world)!.Kind);
    }

    // Breaks if the bar names a monster rooms away, as it did at the start of a level.
    [Fact]
    public void AnEnemyFarOffIsNotNamed()
    {
        var world = WorldOf(_open, At(EntityKind.Banshee, EnemyBarTarget.NearRange + 0.1f));

        Assert.Null(EnemyBarTarget.Pick(world));
    }

    // Breaks if a monster in the next room is named through the wall.
    [Fact]
    public void AnEnemyBehindAWallIsNotNamed()
    {
        var world = WorldOf("..#.....", At(EntityKind.Banshee, 4f));

        Assert.Null(EnemyBarTarget.Pick(world));
    }

    // Breaks if the order of placing, not the distance, decides between enemies not yet hurt.
    [Fact]
    public void OfTwoNearUnhurtEnemiesTheNearestIsNamed()
    {
        var world = WorldOf(_open, At(EntityKind.Banshee, 5f), At(EntityKind.HollowWarden, 3f));

        Assert.Equal(EntityKind.HollowWarden, EnemyBarTarget.Pick(world)!.Kind);
    }

    // Breaks if the bar gives a disguised coffer away.
    [Fact]
    public void ADisguisedCofferIsNotNamed()
    {
        var world = WorldOf(_open, At(EntityKind.GnashingCoffer, TestBalance.Shipped.EnemyOf(EntityKind.GnashingCoffer).AggroRange + 1f));

        Assert.True(world.Entities[1].IsDisguised);
        Assert.Null(EnemyBarTarget.Pick(world));
    }

    // Breaks if the bar stays on the nearer enemy while the hero fights another.
    [Fact]
    public void TheEnemyHurtLastOutranksANearerOne()
    {
        var world = FoughtWorlds.HeroHits(EntityKind.Banshee, EntityKind.HollowWarden);

        Assert.Equal(EntityKind.HollowWarden, EnemyBarTarget.Pick(world)!.Kind);
    }

    // Breaks if a fireball from long range leaves its target unnamed.
    [Fact]
    public void AnEnemyHurtFromFarOffIsNamed()
    {
        var world = HitFromFarOff();

        Assert.Equal(EntityKind.Banshee, EnemyBarTarget.Pick(world)!.Kind);
    }

    // Breaks if the bar keeps naming an enemy the hero hit once and left.
    [Fact]
    public void AnEnemyHurtFarOffIsDroppedWhenTheFightIsOver()
    {
        var world = HitFromFarOff();

        for (int i = 0; i <= EnemyBarTarget.FightTicks; i++) world.Tick();

        Assert.Null(EnemyBarTarget.Pick(world));
    }

    /// <summary>One fireball at a banshee beyond both its notice range and the bar's near range.</summary>
    static World HitFromFarOff()
    {
        var world = WorldOf(_open, At(EntityKind.Banshee, EnemyBarTarget.NearRange + 1f));
        var banshee = world.Entities[1];
        world.Submit(new SelectWeapon(WeaponKind.Fireball));
        world.Submit(new Attack(banshee.Id));
        for (int i = 0; i < GameConfig.TickRate && banshee.LastHitTick < 0; i++) world.Tick();
        if (banshee.LastHitTick < 0) throw new InvalidOperationException("the fireball did not reach the banshee");
        world.Submit(new MoveTo(world.Hero.Pos)); // one ball only
        return world;
    }
}
