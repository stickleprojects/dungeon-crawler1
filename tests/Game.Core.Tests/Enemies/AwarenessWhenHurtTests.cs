using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Enemies;

/// <summary>A hit wakes an enemy, however far off the hero is. Every type in the table is tried, so a new one is covered too.</summary>
public class AwarenessWhenHurtTests
{
    const int RoomSize = 24;
    /// <summary>How far past every notice range the enemy stands (units); within the splash of the hero's longest cast.</summary>
    const float PastNotice = 0.5f;
    /// <summary>Long enough for the slowest enemy to walk the whole way and strike.</summary>
    const int TicksToArrive = GameConfig.TickRate * 12;
    static readonly Vec3 _hero = new(2.5f, 0f, 10.5f);
    static readonly float _farthestNotice = TypeTables.AllEnemies.Max(e => TestBalance.Shipped.EnemyOf(e.Kind).AggroRange);
    static readonly Vec3 _far = new(_hero.X + _farthestNotice + PastNotice, 0f, _hero.Z);

    public static TheoryData<EntityKind> EnemyKinds => new(TypeTables.AllEnemies.Select(e => e.Kind));

    /// <summary>One enemy far off. Nobody loses hit points, so the hit cannot kill it and it cannot kill the hero.</summary>
    static World WorldWithFarEnemy(EntityKind kind) =>
        new(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(RoomSize, RoomSize)), 1, _hero,
            [new EnemyPlacement(kind, _far)], Array.Empty<Vec3>(), TestBalance.Shipped))
        { Immortal = true };

    static Entity Enemy(World w) => w.Entities.Single(e => e.Brain != null);

    static List<WorldEvent> Tick(World w)
    {
        w.Tick();
        return w.DrainEvents();
    }

    /// <summary>A shot at the floor as near it as the fireball goes: its splash does the rest, and a disguised one cannot be targeted.</summary>
    static void HitWithFireball(World w)
    {
        Assert.True(w.Submit(new SelectWeapon(WeaponKind.Fireball)).Accepted);
        float reach = MathF.Min(_far.X - _hero.X, w.Balance.Fireball.Range);
        Assert.True(w.Submit(new Attack(new Vec3(_hero.X + reach, 0f, _hero.Z))).Accepted);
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
