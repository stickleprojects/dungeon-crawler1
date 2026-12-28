using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using System;
using System.Linq;
using Game.Client.Rendering.Overlay;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

/// <summary>Which enemy the health bar at the top right is for.</summary>
public class EnemyBarTargetTests
{
    const float RowZ = 0.5f, HeroX = 0.5f;
    /// <summary>Longer than every distance used here.</summary>
    static readonly string _open = new('.', 16);

    static EnemyPlacement At(EntityKind kind, float distance) => new(kind, new Vec3(HeroX + distance, 0f, RowZ));

    static World WorldOf(string row, params EnemyPlacement[] enemies) => RoomOf(new[] { row }, enemies);

    static World RoomOf(string[] rows, params EnemyPlacement[] enemies) =>
        new(new WorldSetup(TileMap.FromRows(rows), 1, new Vec3(HeroX, 0f, RowZ), enemies, Array.Empty<Vec3>(), TestBalance.Shipped));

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

        Assert.True(world.Hero.Pos.GroundDistanceTo(world.Entities[1].Pos) > EnemyBarTarget.NearRange);
        Assert.Equal(EntityKind.Banshee, EnemyBarTarget.Pick(world)!.Kind);
    }

    // Breaks if the bar keeps naming an enemy the hero hit once and left.
    [Fact]
    public void AnEnemyHurtFarOffIsDroppedWhenTheFightIsOver()
    {
        var world = HitFromFarOff();
        Assert.True(world.Submit(new MoveTo(new Vec3(HeroX, 0f, _open.Length - 0.5f))).Accepted); // to the far corner; she follows, slower

        for (int i = 0; i <= EnemyBarTarget.FightTicks; i++) world.Tick();

        Assert.True(world.Hero.Pos.GroundDistanceTo(world.Entities[1].Pos) > EnemyBarTarget.NearRange);
        Assert.Null(EnemyBarTarget.Pick(world));
    }

    /// <summary>
    /// One fireball at a banshee beyond both its notice range and the bar's near range: thrown at the floor short of her, as far as it
    /// goes, so that its splash reaches her and the hero stays where he is.
    /// </summary>
    static World HitFromFarOff()
    {
        var room = Enumerable.Repeat(_open, _open.Length).ToArray(); // room to walk away from her
        var world = RoomOf(room, At(EntityKind.Banshee, EnemyBarTarget.NearRange + 1f));
        var banshee = world.Entities[1];
        world.Submit(new SelectWeapon(WeaponKind.Fireball));
        float reach = MathF.Min(banshee.Pos.X - HeroX, world.Balance.Fireball.Range);
        world.Submit(new Attack(new Vec3(HeroX + reach, 0f, RowZ)));
        for (int i = 0; i < GameConfig.TickRate + world.Balance.Fireball.WindUpTicks && banshee.LastHitTick < 0; i++) world.Tick();
        if (banshee.LastHitTick < 0) throw new InvalidOperationException("the fireball did not reach the banshee");
        return world;
    }
}
