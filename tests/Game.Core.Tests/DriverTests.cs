using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests;

public class DriverTests
{
    static TileMap Room() => TestWorlds.Map(TestWorlds.OpenRoom(24, 6));
    static readonly Vec3 Start = new(1.5f, 0f, 2.5f);

    [Fact]
    public void GoTo_walks_until_the_hero_arrives()
    {
        var w = TestWorlds.World(Room(), Start);
        var d = new Driver(w, tickLimit: 300);
        Assert.Equal(DriverOutcome.Done, d.GoTo(new Vec3(10.5f, 0f, 2.5f)));
        Assert.True(w.Hero.Pos.GroundDistanceTo(new Vec3(10.5f, 0f, 2.5f)) < 0.2f);
        Assert.True(d.TicksUsed > 0);
    }

    [Fact]
    public void A_rejected_command_is_reported_and_costs_no_ticks()
    {
        var w = TestWorlds.World(Room(), Start);
        var d = new Driver(w, 300);
        Assert.Equal(DriverOutcome.Rejected, d.GoTo(new Vec3(-5f, 0f, 2.5f)));
        Assert.Equal(0, d.TicksUsed);
        Assert.False(string.IsNullOrEmpty(d.LastReason));
    }

    [Fact]
    public void AttackNearest_picks_the_closest_living_enemy_and_kills_it()
    {
        var w = TestWorlds.World(Room(), Start, banshees: new[] { new Vec3(20.5f, 0f, 2.5f), new Vec3(6.5f, 0f, 2.5f) });
        var near = w.Entities.Where(e => e.Kind == EntityKind.Banshee).OrderBy(e => e.Pos.X).First();
        var d = new Driver(w, 900);
        Assert.Equal(DriverOutcome.Done, d.AttackNearest());
        Assert.False(near.IsAlive);
    }

    [Fact]
    public void AttackNearest_with_no_enemies_left_is_rejected()
    {
        var w = TestWorlds.World(Room(), Start);
        Assert.Equal(DriverOutcome.Rejected, new Driver(w, 100).AttackNearest());
    }

    [Fact]
    public void OpenChest_walks_up_and_opens_it()
    {
        var w = TestWorlds.World(Room(), Start, chests: [new Vec3(8.5f, 0f, 2.5f)]);
        var d = new Driver(w, 300);
        Assert.Equal(DriverOutcome.Done, d.OpenChest());
        Assert.True(w.Entities.First(e => e.Kind == EntityKind.Chest).IsOpened);
    }

    [Fact]
    public void Select_changes_the_weapon_without_using_ticks()
    {
        var w = TestWorlds.World(Room(), Start);
        var d = new Driver(w, 100);
        Assert.Equal(DriverOutcome.Done, d.Select(WeaponKind.Fireball));
        Assert.Equal(WeaponKind.Fireball, w.HeroControl.Weapon);
        Assert.Equal(0, d.TicksUsed);
    }

    [Fact]
    public void WaitUntil_stops_when_the_condition_holds_and_times_out_otherwise()
    {
        var w = TestWorlds.World(Room(), Start);
        var d = new Driver(w, 50);
        Assert.Equal(DriverOutcome.Done, d.WaitUntil(x => x.TickCount >= 10));
        Assert.Equal(10, d.TicksUsed);
        Assert.Equal(DriverOutcome.TimedOut, d.WaitUntil(x => false));
        Assert.Equal(50, d.TicksUsed); // the limit is shared by every step
    }

    [Fact]
    public void A_dead_hero_ends_the_step()
    {
        var w = TestWorlds.World(Room(), Start, banshees: new[] { new Vec3(3.5f, 0f, 2.5f), new Vec3(3.5f, 0f, 3.5f), new Vec3(4.5f, 0f, 2.5f) });
        var d = new Driver(w, 3000);
        var r = d.WaitUntil(x => !x.Hero.IsAlive);
        Assert.Equal(DriverOutcome.Done, r);
        Assert.Equal(DriverOutcome.HeroDead, d.GoTo(new Vec3(10.5f, 0f, 2.5f)));
    }

    [Fact]
    public void The_same_script_gives_the_same_state_hash()
    {
        ulong Go()
        {
            var w = TestWorlds.World(Room(), Start, seed: 7, banshees: new[] { new Vec3(12.5f, 0f, 2.5f) }, chests: [new Vec3(5.5f, 0f, 4.5f)]);
            var d = new Driver(w, 2000);
            d.OpenChest(); d.Select(WeaponKind.Fireball); d.AttackNearest();
            return w.StateHash();
        }
        Assert.Equal(Go(), Go());
    }
}

public class ImmortalTests
{
    [Fact]
    public void Immortal_world_keeps_everyone_alive_but_still_reports_the_hits()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(12, 6));
        var w = TestWorlds.World(map, new Vec3(2.5f, 0f, 2.5f), banshees: new[] { new Vec3(3.2f, 0f, 2.5f) });
        w.Immortal = true;
        var d = new Driver(w, 600);
        d.Select(WeaponKind.Melee);
        d.AttackNearest();
        d.WaitTicks(400);
        Assert.True(w.Hero.IsAlive);
        Assert.Equal(TestBalance.Shipped.Hero.Hp, w.Hero.Hp);
        Assert.True(w.Entities[1].IsAlive);
        var ev = w.DrainEvents();
        Assert.Contains(ev, e => e.Kind == EventKind.EnemyAttack);
        Assert.Contains(ev, e => e.Kind == EventKind.EntityDamaged);
        Assert.DoesNotContain(ev, e => e.Kind == EventKind.EntityDied);
    }

    [Fact]
    public void Without_the_flag_the_hero_still_dies()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(12, 6));
        var w = TestWorlds.World(map, new Vec3(2.5f, 0f, 2.5f), banshees: new[] { new Vec3(3.2f, 0f, 2.5f) });
        new Driver(w, 2000).WaitUntil(x => !x.Hero.IsAlive);
        Assert.False(w.Hero.IsAlive);
    }

    // Breaks if a bot goes on playing, or reports a plain finish, after the level is won.
    [Fact]
    public void A_win_ends_the_run_and_every_later_step()
    {
        var hero = new Vec3(2.5f, 0f, 1.5f);
        var world = new World(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(8, 4)), 1, hero, [], [new Vec3(3.5f, 0f, 1.5f)], TestBalance.Shipped) { GoalChest = 0 });
        var driver = new Driver(world, GameConfig.TickRate * 10);

        Assert.Equal(DriverOutcome.LevelCleared, driver.OpenChest());
        Assert.Equal(DriverOutcome.LevelCleared, driver.GoTo(hero));
    }
}
