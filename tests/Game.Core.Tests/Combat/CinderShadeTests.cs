using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>The enemy that keeps its distance and throws fire. The hero is placed by hand, so each test controls where he is.</summary>
public class CinderShadeTests
{
    const int RoomSize = 24;
    static readonly Vec3 _hero = new(10.5f, 0f, 10.5f);
    static EnemyType Type => TestBalance.Shipped.EnemyOf(EntityKind.CinderShade);
    static ThrownBall Ball => Type.Ball!;

    static World WorldOf(string[] rows, Vec3 hero, params (EntityKind Kind, Vec3 Pos)[] enemies) =>
        new(new WorldSetup(TestWorlds.Map(rows), 1, hero, enemies.Select(e => new EnemyPlacement(e.Kind, e.Pos)).ToList(), Array.Empty<Vec3>(), TestBalance.Shipped));

    static World WorldWith(params (EntityKind Kind, Vec3 Pos)[] enemies) => WorldOf(TestWorlds.OpenRoom(RoomSize, RoomSize), _hero, enemies);

    static Vec3 EastOfHero(float units) => new(_hero.X + units, 0f, _hero.Z);

    static World WorldWithShadeAt(float units) => WorldWith((EntityKind.CinderShade, EastOfHero(units)));

    static Entity Shade(World w) => w.Entities.First(e => e.Kind == EntityKind.CinderShade);

    static List<WorldEvent> Run(World w, int ticks)
    {
        var events = new List<WorldEvent>();
        for (int i = 0; i < ticks; i++) { w.Tick(); events.AddRange(w.DrainEvents()); }
        return events;
    }

    static void RunToGather(World w)
    {
        for (int i = 0; i < GameConfig.TickRate && Shade(w).Brain!.State != BrainState.WindUp; i++) w.Tick();
        Assert.Equal(BrainState.WindUp, Shade(w).Brain!.State);
        w.DrainEvents();
    }

    static List<WorldEvent> HeroHurts(IEnumerable<WorldEvent> events, World w) =>
        events.Where(e => e.Kind == EventKind.EntityDamaged && e.EntityId == w.Hero.Id).ToList();

    [Fact]
    public void It_floats_and_waits_while_the_hero_is_beyond_its_aggro_range()
    {
        var w = WorldWithShadeAt(Type.AggroRange + 0.5f);
        Run(w, GameConfig.TickRate);
        Assert.Equal(BrainState.Idle, Shade(w).Brain!.State);
        Assert.True(Shade(w).Pos.Y > 0f);
    }

    [Fact]
    public void Being_hurt_wakes_it_from_beyond_its_aggro_range()
    {
        var w = WorldWithShadeAt(Type.AggroRange + 1.5f);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(Shade(w).Id));
        Run(w, GameConfig.TickRate * 2);
        Assert.NotEqual(BrainState.Idle, Shade(w).Brain!.State);
    }

    [Fact]
    public void The_ball_leaves_it_the_gather_time_after_the_warning_and_not_before()
    {
        var w = WorldWithShadeAt(5f);
        RunToGather(w);
        Run(w, Type.WindUpTicks - 1);
        Assert.Empty(w.Fireballs);
        Run(w, 1);
        Assert.Equal(Shade(w).Id, Assert.Single(w.Fireballs).OwnerId);
    }

    [Fact]
    public void A_hero_who_stands_still_is_burnt_by_it()
    {
        var w = WorldWithShadeAt(5f);
        var hurt = Assert.Single(HeroHurts(Run(w, Type.AttackCooldown), w));
        Assert.InRange(hurt.Amount, Type.DamageMin, Type.DamageMin + Type.DamageSpread - 1);
        Assert.Equal(Shade(w).Id, hurt.OtherId);
    }

    [Fact]
    public void A_hero_who_leaves_the_spot_after_the_throw_is_not_hurt()
    {
        var w = WorldWithShadeAt(5f);
        RunToGather(w);
        Run(w, Type.WindUpTicks);
        w.Hero.PlaceAt(new Vec3(_hero.X, 0f, _hero.Z + Ball.Splash + 0.5f));
        Assert.Empty(HeroHurts(Run(w, GameConfig.TickRate * 2), w));
    }

    [Fact]
    public void It_aims_at_where_the_hero_is_when_it_throws_not_when_the_gather_began()
    {
        var w = WorldWithShadeAt(5f);
        RunToGather(w);
        var moved = new Vec3(_hero.X, 0f, _hero.Z + 2f);
        w.Hero.PlaceAt(moved);
        Run(w, Type.WindUpTicks);
        var target = Assert.Single(w.Fireballs).Target;
        Assert.Equal((moved.X, moved.Z), (target.X, target.Z));
    }

    [Fact]
    public void Being_hit_does_not_interrupt_the_gather()
    {
        var w = WorldWithShadeAt(1.2f);
        RunToGather(w);
        w.Submit(new Attack(Shade(w).Id));
        var events = Run(w, 1); // one sword hit: a second would kill it
        Assert.Equal(CommandResult.Ok, w.Submit(new MoveTo(new Vec3(_hero.X, 0f, _hero.Z + 0.1f))));
        events.AddRange(Run(w, Type.WindUpTicks - 1));
        Assert.True(Shade(w).Hp < Shade(w).MaxHp);
        Assert.Contains(events, e => e.Kind == EventKind.FireballLaunched);
    }

    [Fact]
    public void Gathers_are_an_attack_cooldown_apart()
    {
        var w = WorldWithShadeAt(5f);
        w.Immortal = true;
        var starts = Run(w, Type.AttackCooldown * 3).Where(e => e.Kind == EventKind.EnemyWindUp).Select(e => e.Tick).ToList();
        Assert.Equal(Type.AttackCooldown, starts[1] - starts[0]);
    }

    [Fact]
    public void Its_fire_does_not_hurt_other_enemies()
    {
        var w = WorldWith((EntityKind.CinderShade, EastOfHero(5f)), (EntityKind.Banshee, EastOfHero(0.5f)));
        var banshee = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        var events = Run(w, Type.AttackCooldown);
        Assert.Contains(events, e => e.Kind == EventKind.FireballLanded);
        Assert.Equal(banshee.MaxHp, banshee.Hp);
    }

    [Fact]
    public void The_heros_fireball_still_splashes_it()
    {
        var w = WorldWithShadeAt(5f);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(Shade(w).Id));
        Run(w, GameConfig.TickRate * 3);
        Assert.True(Shade(w).Hp < Shade(w).MaxHp);
    }

    [Fact]
    public void It_backs_away_from_a_near_hero_while_it_cannot_throw()
    {
        var w = WorldWithShadeAt(2f);
        w.Immortal = true;
        RunToGather(w);
        Run(w, Type.WindUpTicks);
        float before = Shade(w).Pos.GroundDistanceTo(w.Hero.Pos);
        Run(w, GameConfig.TickRate);
        Assert.True(Shade(w).Pos.GroundDistanceTo(w.Hero.Pos) > before + 1f);
        Assert.True(Shade(w).IsFacing(w.Hero.Pos, 0.1f));
    }

    [Fact]
    public void It_comes_closer_to_a_far_hero_and_stops_between_its_two_distances()
    {
        var w = WorldWithShadeAt(5f);
        w.Immortal = true;
        Run(w, 1);
        w.Hero.PlaceAt(new Vec3(_hero.X - 5f, 0f, _hero.Z));
        Run(w, GameConfig.TickRate * 5);
        Assert.InRange(Shade(w).Pos.GroundDistanceTo(w.Hero.Pos), Ball.KeepNear, Ball.KeepFar);
    }

    [Fact]
    public void Cornered_it_stays_clear_of_the_walls()
    {
        var w = WorldOf(TestWorlds.OpenRoom(6, 6), new Vec3(2.5f, 0f, 2.5f), (EntityKind.CinderShade, new Vec3(3.5f, 0f, 3.5f)));
        w.Immortal = true;
        for (int i = 0; i < GameConfig.TickRate * 6; i++)
        {
            w.Tick();
            var p = Shade(w).Pos;
            Assert.True(w.Map.IsFloor(p.TileX, p.TileZ), $"tick {w.TickCount}: in a wall at {p.X}, {p.Z}");
        }
    }

    [Fact]
    public void Behind_a_wall_it_does_not_throw_but_comes_round()
    {
        var rows = new[] { "#########", "#...#...#", "#...#...#", "#.......#", "#########" };
        var w = WorldOf(rows, new Vec3(5.5f, 0f, 1.5f), (EntityKind.CinderShade, new Vec3(6.5f, 0f, 1.5f)));
        w.Immortal = true;
        Run(w, 1); // it has to see the hero to wake
        w.Hero.PlaceAt(new Vec3(2.5f, 0f, 1.5f));
        var start = Shade(w).Pos;
        var events = Run(w, 5);
        Assert.DoesNotContain(events, e => e.Kind == EventKind.EnemyWindUp);
        Assert.NotEqual(start, Shade(w).Pos);
        Assert.Contains(Run(w, GameConfig.TickRate * 4), e => e.Kind == EventKind.FireballLaunched);
    }
}
