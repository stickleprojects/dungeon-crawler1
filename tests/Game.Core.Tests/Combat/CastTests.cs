using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>The hero's cast: wind-up, one ball an order, and what stops it.</summary>
public class CastTests
{
    static readonly Vec3 Start = new(1.5f, 0f, 2.5f);
    static readonly Vec3 Spot = new(6.5f, 0f, 2.5f);
    static int WindUp => TestBalance.Shipped.Fireball.WindUpTicks;
    static int Wait => TestBalance.Shipped.Fireball.CooldownTicks;

    static World Room(params Vec3[] banshees)
    {
        var w = TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(24, 6)), Start, banshees: banshees);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        return w;
    }

    /// <summary>Ticks the world, and returns the tick of each ball thrown.</summary>
    static List<int> Launches(World w, int ticks)
    {
        var thrown = new List<int>();
        for (int i = 0; i < ticks; i++)
        {
            w.Tick();
            thrown.AddRange(w.DrainEvents().Where(e => e.Kind == EventKind.FireballLaunched).Select(e => e.Tick));
        }
        return thrown;
    }

    // Breaks if the ball leaves early or late, or the order goes on throwing.
    [Fact]
    public void One_order_throws_one_ball_after_the_wind_up()
    {
        var w = Room();
        w.Submit(new Attack(Spot));

        Assert.Equal(new[] { 1 + WindUp }, Launches(w, 4 * Wait));
    }

    // Breaks if a cast at an enemy repeats until it dies.
    [Fact]
    public void An_aimed_cast_at_an_enemy_throws_one_ball_however_long_it_lives()
    {
        var w = Room(new Vec3(8.5f, 0f, 2.5f));
        w.Immortal = true;
        w.Submit(new Attack(w.Entities.Single(e => e.IsEnemy).Id));

        Assert.Single(Launches(w, 4 * Wait));
    }

    // Breaks if a release during the wait is lost, or does not wait for it.
    [Fact]
    public void A_release_during_the_wait_is_thrown_when_the_wait_is_over()
    {
        var w = Room();
        w.Submit(new Attack(Spot));
        var first = Launches(w, WindUp / 2); // released again while still winding up
        w.Submit(new Attack(Spot));

        var thrown = first.Concat(Launches(w, 4 * Wait)).ToList();

        // The wait runs from the start of the first wind-up (tick 1), so the second starts at 1 + Wait.
        Assert.Equal(new[] { 1 + WindUp, 1 + Wait + WindUp }, thrown);
    }

    // Breaks if moving keeps the ball, or keeps the wait.
    [Fact]
    public void Moving_during_the_wind_up_drops_the_ball_and_the_wait()
    {
        var w = Room();
        w.Submit(new Attack(Spot));
        Launches(w, WindUp / 2);
        w.Submit(new MoveTo(new Vec3(1.5f, 0f, 4.5f)));

        Assert.Contains(w.DrainEvents(), e => e.Kind == EventKind.CastCancelled);
        Assert.Empty(Launches(w, 2 * Wait));
        Assert.Equal(0, w.HeroControl.Cooldown);
        Assert.False(w.HeroControl.IsCasting);
    }

    // Breaks if a blow from the sword, ordered while winding up, waits for a ball that was given up.
    [Fact]
    public void Taking_up_the_sword_to_strike_drops_the_cast()
    {
        var w = Room(new Vec3(2.4f, 0f, 2.5f));
        var banshee = w.Entities.Single(e => e.IsEnemy);
        w.Submit(new Attack(Spot));
        w.Tick();
        w.Submit(new SelectWeapon(WeaponKind.Melee));
        w.Submit(new Attack(banshee.Id));

        Assert.Empty(Launches(w, 2 * Wait));
    }

    // Breaks if swapping to the fire staff turns a sword fight into a cast nobody aimed.
    [Fact]
    public void Changing_weapon_during_a_sword_fight_does_not_cast()
    {
        var w = Room(new Vec3(2.4f, 0f, 2.5f));
        w.Immortal = true;
        w.Submit(new SelectWeapon(WeaponKind.Melee));
        w.Submit(new Attack(w.Entities.Single(e => e.IsEnemy).Id));
        w.Tick();
        w.Submit(new SelectWeapon(WeaponKind.Fireball));

        Assert.Empty(Launches(w, 2 * Wait));
    }

    // Breaks if a blow stops the wind-up.
    [Fact]
    public void Being_hurt_does_not_stop_the_wind_up()
    {
        var w = Room(new Vec3(2.2f, 0f, 2.5f));
        w.Submit(new Attack(Spot));

        Assert.Single(Launches(w, WindUp + 1));
        Assert.True(w.Hero.Hp < w.Hero.MaxHp, "she struck him while he wound up");
    }

    // Breaks if the ball goes where the enemy stood when the order was given.
    [Fact]
    public void A_cast_at_an_enemy_goes_where_it_stands_when_the_ball_leaves()
    {
        var w = Room(new Vec3(7.5f, 0f, 2.5f));
        var banshee = w.Entities.Single(e => e.IsEnemy);
        var atOrder = banshee.Pos;
        w.Submit(new Attack(banshee.Id));
        Launches(w, WindUp + 1);

        var ball = w.Fireballs.Single();
        Assert.NotEqual(atOrder.X, banshee.Pos.X); // she came closer meanwhile
        Assert.Equal(banshee.Pos.X, ball.Target.X, 0.1f); // one step of hers since the launch
    }
}
