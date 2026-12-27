using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;
using static Game.Core.Tests.Balancing.BalanceText;

namespace Game.Core.Tests.Combat;

/// <summary>
/// The enemy that bursts. The hero is placed by hand. A disguised coffer stands in for "another monster": it does not move, so each
/// test controls where it is, and it is out of the hero's way.
/// </summary>
public class EmberWispTests
{
    const int RoomSize = 24;
    const float StartUnits = 3f; // within its notice, outside its fuse range
    static readonly Vec3 _hero = new(10.5f, 0f, 10.5f);
    static EnemyType Type => TestBalance.Shipped.EnemyOf(EntityKind.EmberWisp);

    static World WorldOf(string[] rows, Vec3 hero, Balance balance, params (EntityKind Kind, Vec3 Pos)[] enemies) =>
        new(new WorldSetup(TestWorlds.Map(rows), 1, hero, enemies.Select(e => new EnemyPlacement(e.Kind, e.Pos)).ToList(), Array.Empty<Vec3>(), balance));

    static World WorldWith(params (EntityKind Kind, Vec3 Pos)[] enemies) => WorldOf(TestWorlds.OpenRoom(RoomSize, RoomSize), _hero, TestBalance.Shipped, enemies);

    static Vec3 EastOfHero(float units) => new(_hero.X + units, 0f, _hero.Z);

    static (EntityKind, Vec3) WispAt(float unitsEast) => (EntityKind.EmberWisp, EastOfHero(unitsEast));

    static Entity Wisp(World w) => w.Entities.First(e => e.Kind == EntityKind.EmberWisp);

    static List<WorldEvent> Run(World w, int ticks)
    {
        var events = new List<WorldEvent>();
        for (int i = 0; i < ticks; i++) { w.Tick(); events.AddRange(w.DrainEvents()); }
        return events;
    }

    static void RunToSwell(World w)
    {
        for (int i = 0; i < GameConfig.TickRate * 4 && Wisp(w).Brain!.State != BrainState.WindUp; i++) w.Tick();
        Assert.Equal(BrainState.WindUp, Wisp(w).Brain!.State);
        w.DrainEvents();
    }

    static List<WorldEvent> Hurts(IEnumerable<WorldEvent> events, Entity of) =>
        events.Where(e => e.Kind == EventKind.EntityDamaged && e.EntityId == of.Id).ToList();

    [Fact]
    public void It_floats_and_waits_while_the_hero_is_beyond_its_aggro_range()
    {
        var w = WorldWith(WispAt(Type.AggroRange + 0.5f));
        Run(w, GameConfig.TickRate);
        Assert.Equal(BrainState.Idle, Wisp(w).Brain!.State);
        Assert.True(Wisp(w).Pos.Y > 0f);
    }

    [Fact]
    public void It_drifts_up_and_swells_only_once_it_is_near()
    {
        var w = WorldWith(WispAt(StartUnits));
        RunToSwell(w);
        Assert.InRange(Wisp(w).Pos.GroundDistanceTo(w.Hero.Pos), 0f, Type.AttackRange);
    }

    [Fact]
    public void It_bursts_its_wind_up_after_it_swells_and_not_before()
    {
        var w = WorldWith(WispAt(StartUnits));
        RunToSwell(w);

        Assert.DoesNotContain(Run(w, Type.WindUpTicks - 1), e => e.Kind == EventKind.Burst);
        var events = Run(w, 1);

        Assert.Single(events, e => e.Kind == EventKind.Burst);
        Assert.False(Wisp(w).IsAlive);
        var hurt = Assert.Single(Hurts(events, w.Hero));
        Assert.InRange(hurt.Amount, Type.DamageMin, Type.DamageMin + Type.DamageSpread - 1);
        Assert.Equal(Wisp(w).Id, hurt.OtherId);
    }

    // Breaks if a wisp whose fuse ran out has no time of death: the client fades its corpse from its last hit.
    [Fact]
    public void Its_death_by_the_fuse_is_stamped_on_it()
    {
        var w = WorldWith(WispAt(StartUnits));
        RunToSwell(w);
        var died = Run(w, Type.WindUpTicks).Single(e => e.Kind == EventKind.EntityDied);
        Assert.Equal(died.Tick, Wisp(w).LastHitTick);
    }

    [Fact]
    public void A_hero_who_walks_out_of_the_burst_is_not_hurt()
    {
        var w = WorldWith(WispAt(StartUnits));
        RunToSwell(w);
        w.Submit(new MoveTo(EastOfHero(-4f)));

        var events = Run(w, Type.WindUpTicks);

        Assert.Single(events, e => e.Kind == EventKind.Burst);
        Assert.Empty(Hurts(events, w.Hero));
    }

    [Fact]
    public void A_sword_blow_sets_it_off_in_the_heros_face()
    {
        var w = WorldWith(WispAt(StartUnits));
        RunToSwell(w);
        w.Submit(new Attack(Wisp(w).Id));

        var events = Run(w, 1);

        Assert.Single(events, e => e.Kind == EventKind.Burst);
        Assert.Contains(Hurts(events, w.Hero), e => e.OtherId == Wisp(w).Id);
    }

    [Fact]
    public void Killed_from_afar_it_bursts_where_it_is_and_the_hero_is_not_hurt()
    {
        var w = WorldWith(WispAt(6f));
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(Wisp(w).Id));

        var events = Run(w, GameConfig.TickRate + TestBalance.Shipped.Fireball.WindUpTicks);

        var burst = Assert.Single(events, e => e.Kind == EventKind.Burst);
        Assert.True(burst.Pos.GroundDistanceTo(w.Hero.Pos) > Type.BurstRadius);
        Assert.Empty(Hurts(events, w.Hero));
    }

    [Fact]
    public void Its_burst_hurts_the_monsters_in_reach_and_no_others()
    {
        var w = WorldWith(WispAt(StartUnits), (EntityKind.GnashingCoffer, EastOfHero(2f)), (EntityKind.GnashingCoffer, EastOfHero(-2f)));
        var coffers = w.Entities.Where(e => e.Kind == EntityKind.GnashingCoffer).ToList();
        var (near, far) = (coffers[0], coffers[1]); // in the order placed
        RunToSwell(w);

        var events = Run(w, Type.WindUpTicks);

        Assert.Single(Hurts(events, near));
        Assert.Empty(Hurts(events, far));
    }

    [Fact]
    public void A_wall_shields_from_the_burst()
    {
        var rows = TestWorlds.OpenRoom(RoomSize, RoomSize);
        rows[11] = rows[11].Remove(11, 1).Insert(11, "#");
        // Placed within its fuse range, so it does not walk off the spot.
        var w = WorldOf(rows, new Vec3(10.55f, 0f, 10.9f), TestBalance.Shipped,
            (EntityKind.EmberWisp, new Vec3(11.5f, 0f, 10.9f)), (EntityKind.GnashingCoffer, new Vec3(11.5f, 0f, 12.1f)));
        var shielded = w.Entities.Single(e => e.Kind == EntityKind.GnashingCoffer);
        RunToSwell(w);
        Assert.True(Wisp(w).Pos.GroundDistanceTo(shielded.Pos) <= Type.BurstRadius, "the setup must put the coffer in reach");

        Assert.Empty(Hurts(Run(w, Type.WindUpTicks), shielded));
    }

    [Fact]
    public void One_burst_sets_off_the_wisp_beside_it()
    {
        var w = WorldWith(WispAt(StartUnits), WispAt(StartUnits + 1f));
        var events = Run(w, GameConfig.TickRate * 4);

        var bursts = events.Where(e => e.Kind == EventKind.Burst).ToList();
        Assert.Equal(2, bursts.Count);
        Assert.Equal(bursts[0].Tick, bursts[1].Tick);
    }

    // Breaks if a monster the burst killed, its turn still to come that tick, is put back on its feet because the hero died too.
    [Fact]
    public void A_burst_that_kills_the_hero_and_a_monster_leaves_both_dead()
    {
        var banshee = BalanceKeys.Enemy(TypeTables.Entity(EntityKind.Banshee).Name);
        var balance = Balance.Parse(TestBalance.Text
            .Replace("hero.hp = 30", "hero.hp = 1")
            .Replace($"{banshee.Hp.Name} = 12", $"{banshee.Hp.Name} = 1")
            .Replace($"{banshee.DamageMin.Name} = 2", $"{banshee.DamageMin.Name} = 0")
            .Replace($"{banshee.DamageMax.Name} = 4", $"{banshee.DamageMax.Name} = 0"));
        Assert.Equal((1, 1), (balance.Hero.Hp, balance.MaxHpOf(EntityKind.Banshee)));
        var w = WorldOf(TestWorlds.OpenRoom(RoomSize, RoomSize), _hero, balance, WispAt(StartUnits), (EntityKind.Banshee, EastOfHero(-0.3f)));

        Run(w, GameConfig.TickRate * 4);

        Assert.All(w.Entities, e => Assert.False(e.IsAlive));
    }

    // Breaks if the stress run, which keeps its enemies for the whole of it, loses its wisps to their own fuses.
    [Fact]
    public void In_an_immortal_world_it_bursts_and_lives()
    {
        var w = WorldWith(WispAt(StartUnits));
        w.Immortal = true;
        RunToSwell(w);

        Assert.Single(Run(w, Type.WindUpTicks), e => e.Kind == EventKind.Burst);
        Assert.True(Wisp(w).IsAlive);
    }

    [Fact]
    public void A_burster_gets_its_fuse_and_its_reach_from_the_file()
    {
        var keys = BalanceKeys.Enemy(TypeTables.Entity(EntityKind.EmberWisp).Name);
        var wisp = Balance.Parse(With((keys.WindUp, 9), (keys.BurstRadius, 2.5f))).EnemyOf(EntityKind.EmberWisp);
        Assert.Equal((9, 9, 2.5f), (wisp.WindUpTicks, wisp.AttackCooldown, wisp.BurstRadius));
    }
}
