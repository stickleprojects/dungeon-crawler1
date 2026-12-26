using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>A hit wakes an enemy, however far off the hero is. Every type in the table is tried, so a new one is covered too.</summary>
public class WakeWhenHurtTests
{
    const int RoomSize = 24;
    /// <summary>How far inside fireball range the enemy stands (units): past every notice range, and still a shot the hero can take from where he is.</summary>
    const float InsideFireballRange = 0.5f;
    /// <summary>Long enough for the slowest enemy to walk the whole way and strike.</summary>
    const int TicksToArrive = GameConfig.TickRate * 12;
    static readonly Vec3 _hero = new(2.5f, 0f, 10.5f);
    static readonly Vec3 _far = new(_hero.X + TestBalance.Shipped.Fireball.Range - InsideFireballRange, 0f, _hero.Z);

    public static TheoryData<EntityKind> EnemyKinds => new(TypeTables.AllEnemies.Select(e => e.Kind));

    /// <summary>One enemy far off. Nobody loses hit points, so the hit cannot kill it and it cannot kill the hero.</summary>
    static World WorldWithFarEnemy(EntityKind kind) =>
        new(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(RoomSize, RoomSize)), 1, _hero,
            [new EnemyPlacement(kind, _far)], Array.Empty<Vec3>(), TestBalance.Shipped)) { Immortal = true };

    static Entity Enemy(World w) => w.Entities.Single(e => e.Brain != null);

    static List<WorldEvent> Tick(World w)
    {
        w.Tick();
        return w.DrainEvents();
    }

    /// <summary>A shot at the floor under it: a disguised one cannot be targeted.</summary>
    static void HitWithFireball(World w)
    {
        Assert.True(w.Submit(new SelectWeapon(WeaponKind.Fireball)).Accepted);
        Assert.True(w.Submit(new Attack(Enemy(w).Pos)).Accepted);
        for (int i = 0; i < GameConfig.TickRate * 2; i++)
            if (Tick(w).Any(e => e.Kind == EventKind.EntityDamaged && e.EntityId == Enemy(w).Id)) return;
        Assert.Fail("the fireball never hurt it");
    }

    [Theory]
    [MemberData(nameof(EnemyKinds))]
    public void Left_alone_it_stays_asleep_that_far_off(EntityKind kind)
    {
        var w = WorldWithFarEnemy(kind);
        for (int i = 0; i < GameConfig.TickRate; i++) w.Tick();
        Assert.Equal(BrainState.Idle, Enemy(w).Brain!.State);
    }

    [Theory]
    [MemberData(nameof(EnemyKinds))]
    public void Hit_from_far_off_it_stays_awake_until_it_has_come_and_hurt_the_hero(EntityKind kind)
    {
        var w = WorldWithFarEnemy(kind);
        HitWithFireball(w);
        for (int i = 0; i < TicksToArrive; i++)
        {
            var events = Tick(w);
            Assert.NotEqual(BrainState.Idle, Enemy(w).Brain!.State);
            if (events.Any(e => e.Kind == EventKind.EntityDamaged && e.EntityId == w.Hero.Id)) return;
        }
        Assert.Fail($"it never reached the hero: {Enemy(w).Pos.GroundDistanceTo(w.Hero.Pos)} units off");
    }
}
