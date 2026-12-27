using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Movement;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>The enemy that warns before it strikes. The hero is placed by hand, so each test controls where he is at the blow.</summary>
public class HollowWardenTests
{
    const int RoomSize = 24;
    static readonly Vec3 _hero = new(10.5f, 0f, 10.5f);
    static EnemyType Type => TestBalance.Shipped.EnemyOf(EntityKind.HollowWarden);

    static World WorldWith(params (EntityKind Kind, Vec3 Pos)[] enemies) =>
        new(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(RoomSize, RoomSize)), 1, _hero,
            enemies.Select(e => new EnemyPlacement(e.Kind, e.Pos)).ToList(), Array.Empty<Vec3>(), TestBalance.Shipped));

    static Vec3 EastOfHero(float units) => new(_hero.X + units, 0f, _hero.Z);

    static World WorldWithWardenAt(float units) => WorldWith((EntityKind.HollowWarden, EastOfHero(units)));

    static Entity Warden(World w) => w.Entities.First(e => e.Kind == EntityKind.HollowWarden);

    static List<WorldEvent> Run(World w, int ticks)
    {
        var events = new List<WorldEvent>();
        for (int i = 0; i < ticks; i++) { w.Tick(); events.AddRange(w.DrainEvents()); }
        return events;
    }

    /// <summary>Ticks until the wind-up starts.</summary>
    static void RunToWindUp(World w)
    {
        for (int i = 0; i < GameConfig.TickRate && Warden(w).Brain!.State != BrainState.WindUp; i++) w.Tick();
        Assert.Equal(BrainState.WindUp, Warden(w).Brain!.State);
        w.DrainEvents();
    }

    static int HeroHurts(IEnumerable<WorldEvent> events, World w) => events.Count(e => e.Kind == EventKind.EntityDamaged && e.EntityId == w.Hero.Id);

    [Fact]
    public void It_stands_while_the_hero_is_beyond_its_aggro_range()
    {
        var w = WorldWithWardenAt(Type.AggroRange + 0.5f);
        Run(w, GameConfig.TickRate);
        Assert.Equal(BrainState.Idle, Warden(w).Brain!.State);
    }

    [Fact]
    public void Being_hurt_wakes_it_from_beyond_its_aggro_range()
    {
        var w = WorldWithWardenAt(Type.AggroRange + 1.5f);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(Warden(w).Id));
        Run(w, GameConfig.TickRate * 2);
        Assert.NotEqual(BrainState.Idle, Warden(w).Brain!.State);
    }

    [Fact]
    public void The_blow_lands_the_warning_time_after_the_wind_up_and_not_before()
    {
        var w = WorldWithWardenAt(1.5f);
        RunToWindUp(w);
        Assert.Equal(0, HeroHurts(Run(w, Type.WindUpTicks - 1), w));
        var blow = Run(w, 1).Single(e => e.Kind == EventKind.EntityDamaged);
        Assert.InRange(blow.Amount, Type.DamageMin, Type.DamageMin + Type.DamageSpread - 1);
    }

    [Fact]
    public void Stepping_out_of_reach_during_the_wind_up_avoids_the_blow()
    {
        var w = WorldWithWardenAt(1.5f);
        RunToWindUp(w);
        w.Hero.PlaceAt(new Vec3(_hero.X - 1f, 0f, _hero.Z));
        Assert.Equal(0, HeroHurts(Run(w, Type.WindUpTicks), w));
    }

    [Fact]
    public void Getting_behind_it_during_the_wind_up_avoids_the_blow()
    {
        var w = WorldWithWardenAt(1.5f);
        RunToWindUp(w);
        w.Hero.PlaceAt(new Vec3(Warden(w).Pos.X + 1f, 0f, _hero.Z)); // still in reach, on its far side
        Assert.Equal(0, HeroHurts(Run(w, Type.WindUpTicks), w));
    }

    [Fact]
    public void Being_hit_does_not_interrupt_the_wind_up()
    {
        var w = WorldWithWardenAt(1.2f);
        RunToWindUp(w);
        w.Submit(new Attack(Warden(w).Id));
        var events = Run(w, Type.WindUpTicks);
        Assert.True(Warden(w).Hp < Warden(w).MaxHp);
        Assert.Equal(1, HeroHurts(events, w));
    }

    [Fact]
    public void Wind_ups_are_an_attack_cooldown_apart()
    {
        var w = WorldWithWardenAt(1.5f);
        w.Immortal = true;
        var starts = Run(w, Type.AttackCooldown * 3).Where(e => e.Kind == EventKind.EnemyWindUp).Select(e => e.Tick).ToList();
        Assert.Equal(Type.AttackCooldown + 1, starts[1] - starts[0]); // one tick to leave the recovery
    }

    [Fact]
    public void It_neither_moves_nor_turns_until_it_has_recovered()
    {
        var w = WorldWithWardenAt(1.5f);
        RunToWindUp(w);
        var (pos, facing) = (Warden(w).Pos, Warden(w).Facing);
        w.Hero.PlaceAt(new Vec3(_hero.X, 0f, _hero.Z + 4f));
        Run(w, Type.AttackCooldown - 2);
        Assert.Equal((pos, facing), (Warden(w).Pos, Warden(w).Facing));
    }

    [Theory]
    [InlineData(EntityKind.HollowWarden)]
    [InlineData(EntityKind.Banshee)]
    public void No_enemy_ever_comes_closer_to_it_than_its_spacing(EntityKind other)
    {
        var w = WorldWith((EntityKind.HollowWarden, EastOfHero(4f)), (other, new Vec3(_hero.X + 4f, 0f, _hero.Z + 1.5f)),
            (other, new Vec3(_hero.X + 5.5f, 0f, _hero.Z)));
        w.Immortal = true;
        var warden = Warden(w);
        for (int i = 0; i < GameConfig.TickRate * 10; i++)
        {
            w.Tick();
            foreach (var e in w.Entities.Where(e => e.IsEnemy && e != warden))
                Assert.True(e.Pos.GroundDistanceTo(warden.Pos) >= Type.Spacing - 0.001f, $"tick {w.TickCount}: {e.Id} at {e.Pos.GroundDistanceTo(warden.Pos)}");
        }
    }

    [Fact]
    public void The_solid_rule_lets_two_that_overlap_move_apart()
    {
        var mover = new Neighbour(EastOfHero(0.5f), Type.Spacing, Solid: true);
        var other = new Neighbour(_hero, Type.Spacing, Solid: true);
        Assert.False(EnemySpacing.BreaksSolidRule(mover, EastOfHero(0.6f), other));
        Assert.True(EnemySpacing.BreaksSolidRule(mover, EastOfHero(0.4f), other));
    }

    [Fact]
    public void It_goes_idle_when_the_hero_is_dead()
    {
        var w = WorldWithWardenAt(1.5f);
        RunToWindUp(w);
        w.Hero.LoseHp(w.Hero.MaxHp);
        Run(w, 1);
        Assert.Equal(BrainState.Idle, Warden(w).Brain!.State);
    }
}
