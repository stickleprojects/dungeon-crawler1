using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>The chest that bites. The hero is placed by hand, so each test controls how near he is.</summary>
public class GnashingCofferTests
{
    const int RoomSize = 24;
    static readonly Vec3 _hero = new(10.5f, 0f, 10.5f);
    static EnemyType Type => TestBalance.Shipped.EnemyOf(EntityKind.GnashingCoffer);
    static HopGait Gait => Type.Hop!;
    static float BeyondWaking => Type.AggroRange + 1f;

    static World WorldOf(string[] rows, Vec3 hero, Vec3 coffer) =>
        new(new WorldSetup(TestWorlds.Map(rows), 1, hero, new[] { new EnemyPlacement(EntityKind.GnashingCoffer, coffer) }, Array.Empty<Vec3>(), TestBalance.Shipped));

    static World WorldWithCofferAt(float units) =>
        WorldOf(TestWorlds.OpenRoom(RoomSize, RoomSize), _hero, new Vec3(_hero.X + units, 0f, _hero.Z));

    static Entity Coffer(World w) => w.Entities.Single(e => e.Kind == EntityKind.GnashingCoffer);

    static List<WorldEvent> Run(World w, int ticks)
    {
        var events = new List<WorldEvent>();
        for (int i = 0; i < ticks; i++) { w.Tick(); events.AddRange(w.DrainEvents()); }
        return events;
    }

    static List<WorldEvent> RunUntil(World w, Func<bool> done)
    {
        var events = new List<WorldEvent>();
        for (int i = 0; i < GameConfig.TickRate * 10 && !done(); i++) events.AddRange(Run(w, 1));
        Assert.True(done());
        return events;
    }

    static int Damage(IEnumerable<WorldEvent> events, int id) =>
        events.Where(e => e.Kind == EventKind.EntityDamaged && e.EntityId == id).Sum(e => e.Amount);

    [Fact]
    public void It_passes_for_a_closed_chest_while_the_hero_keeps_away()
    {
        var w = WorldWithCofferAt(BeyondWaking);
        var events = Run(w, GameConfig.TickRate);
        Assert.Empty(events);
        Assert.True(Coffer(w).LooksLikeClosedChest);
        Assert.False(Coffer(w).IsEnemy);
    }

    [Fact]
    public void It_cannot_be_ordered_attacked_while_it_passes_for_a_chest()
    {
        var w = WorldWithCofferAt(BeyondWaking);
        Assert.False(w.Submit(new Attack(Coffer(w).Id)).Accepted);
    }

    [Fact]
    public void It_wakes_when_the_hero_comes_near()
    {
        var w = WorldWithCofferAt(Type.AggroRange - 0.1f);
        var events = Run(w, 1);
        Assert.Equal(EventKind.EnemyWoke, Assert.Single(events).Kind);
        Assert.True(Coffer(w).IsEnemy);
        Assert.False(Coffer(w).LooksLikeChest);
    }

    [Fact]
    public void A_wall_between_them_lets_it_sleep()
    {
        var w = WorldOf(new[] { "......", "...#..", "......" }, new Vec3(2.9f, 0f, 1.5f), new Vec3(4.1f, 0f, 1.5f));
        Run(w, GameConfig.TickRate);
        Assert.True(Coffer(w).IsDisguised);
    }

    [Fact]
    public void Trying_to_open_it_wakes_it_before_the_hero_gets_there_and_opens_nothing()
    {
        var w = WorldWithCofferAt(5f);
        Assert.True(w.Submit(new OpenChest(Coffer(w).Id)).Accepted);
        var events = RunUntil(w, () => !Coffer(w).IsDisguised);
        events.AddRange(Run(w, 1));
        Assert.DoesNotContain(events, e => e.Kind == EventKind.ChestOpened);
        Assert.Equal(CommandOrder.None, w.HeroControl.Order);
    }

    [Fact]
    public void A_fireball_on_the_floor_beside_it_wakes_and_hurts_it()
    {
        var w = WorldWithCofferAt(6f);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        var beside = Coffer(w).Pos;
        Assert.True(w.Submit(new Attack(new Vec3(beside.X, 0f, beside.Z + 0.8f))).Accepted);
        RunUntil(w, () => !Coffer(w).IsDisguised);
        Assert.True(Coffer(w).Hp < Coffer(w).MaxHp);
    }

    [Fact]
    public void It_neither_moves_nor_bites_until_its_lid_is_up()
    {
        var w = WorldWithCofferAt(Type.AttackRange - 0.1f);
        Run(w, 1);
        var at = Coffer(w).Pos;
        var events = Run(w, Gait.WakeTicks - 1);
        Assert.Empty(events);
        Assert.Equal(at, Coffer(w).Pos);
    }

    [Fact]
    public void It_bites_the_gape_time_after_it_gapes_and_not_before()
    {
        var w = WorldWithCofferAt(Type.AttackRange - 0.1f);
        RunUntil(w, () => Coffer(w).Brain!.State == BrainState.WindUp);
        Assert.Equal(0, Damage(Run(w, Type.WindUpTicks - 1), w.Hero.Id));
        Assert.InRange(Damage(Run(w, 1), w.Hero.Id), Type.DamageMin, Type.DamageMin + Type.DamageSpread - 1);
    }

    [Fact]
    public void A_hero_who_steps_away_from_the_gape_is_not_bitten()
    {
        var w = WorldWithCofferAt(Type.AttackRange - 0.1f);
        RunUntil(w, () => Coffer(w).Brain!.State == BrainState.WindUp);
        w.Submit(new MoveTo(new Vec3(_hero.X - 4f, 0f, _hero.Z)));
        Assert.Equal(0, Damage(Run(w, Type.WindUpTicks), w.Hero.Id));
    }

    [Fact]
    public void It_comes_after_the_hero_in_hops_that_leave_the_ground_and_land()
    {
        var w = WorldWithCofferAt(Type.AggroRange - 0.1f);
        Run(w, 1);
        w.Submit(new MoveTo(new Vec3(_hero.X - 8f, 0f, _hero.Z)));
        Run(w, Gait.WakeTicks);
        var heights = new List<float>();
        float fromX = Coffer(w).Pos.X;
        for (int i = 0; i < Gait.AirTicks + Gait.RestTicks; i++) { Run(w, 1); heights.Add(Coffer(w).Pos.Y); }

        Assert.InRange(heights.Max(), Gait.Height * 0.9f, Gait.Height);
        Assert.All(heights.Skip(Gait.AirTicks - 1), height => Assert.Equal(0f, height));
        Assert.Equal(Type.Speed * Gait.AirTicks * GameConfig.TickSeconds, fromX - Coffer(w).Pos.X, 2);
    }

    [Fact]
    public void Killing_it_leaves_it_on_the_ground_and_counts_as_opening_a_chest()
    {
        var w = WorldWithCofferAt(Type.AggroRange - 0.1f);
        w.Immortal = false;
        var events = Run(w, 1);
        w.Submit(new Attack(Coffer(w).Id));
        events.AddRange(RunUntil(w, () => !Coffer(w).IsAlive));

        Assert.Equal(Coffer(w).Id, Assert.Single(events, e => e.Kind == EventKind.ChestOpened).EntityId);
        Assert.Equal(0f, Coffer(w).Pos.Y);
    }
}
