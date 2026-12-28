using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Heroes;

/// <summary>The hero's cast: wind-up, one ball an order, and what stops it.</summary>
public class HeroCastTests
{
    static readonly Vec3 Start = new(1.5f, 0f, 2.5f);
    static readonly Vec3 Spot = new(6.5f, 0f, 2.5f);
    /// <summary>A walk away from the row the cast is thrown along.</summary>
    static readonly Vec3 Aside = new(1.5f, 0f, 4.5f);
    /// <summary>Banshees: one near enough to strike at once, one in the sword's reach, and two that have to come closer.</summary>
    static readonly Vec3 Striking = new(2.2f, 0f, 2.5f), InSwordReach = new(2.4f, 0f, 2.5f), Approaching = new(7.5f, 0f, 2.5f), Distant = new(8.5f, 0f, 2.5f);
    const int RoomWidth = 24, RoomDepth = 6;
    /// <summary>The first tick of a new world: an order given before it starts its wind-up on it.</summary>
    const int FirstTick = 1;
    /// <summary>Long enough for a ball that should not come to have come.</summary>
    static int SeveralWaits => 4 * Wait;
    static int WindUp => TestBalance.Shipped.Fireball.WindUpTicks;
    static int Wait => TestBalance.Shipped.Fireball.CooldownTicks;

    static World Room(params Vec3[] banshees)
    {
        var w = TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(RoomWidth, RoomDepth)), Start, banshees: banshees);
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

        Assert.Equal(new[] { FirstTick + WindUp }, Launches(w, SeveralWaits));
    }

    // Breaks if a cast at an enemy repeats until it dies.
    [Fact]
    public void An_aimed_cast_at_an_enemy_throws_one_ball_however_long_it_lives()
    {
        var w = Room(Distant);
        w.Immortal = true;
        w.Submit(new Attack(w.Entities.Single(e => e.IsEnemy).Id));

        Assert.Single(Launches(w, SeveralWaits));
    }

    // Breaks if a release during the wait is lost, or does not wait for it.
    [Fact]
    public void A_release_during_the_wait_is_thrown_when_the_wait_is_over()
    {
        var w = Room();
        w.Submit(new Attack(Spot));
        var first = Launches(w, WindUp / 2); // released again while still winding up
        w.Submit(new Attack(Spot));

        var thrown = first.Concat(Launches(w, SeveralWaits)).ToList();

        // The wait runs from the start of the first wind-up, so the second starts that long after the first.
        Assert.Equal(new[] { FirstTick + WindUp, FirstTick + Wait + WindUp }, thrown);
    }

    // Breaks if moving keeps the ball, or keeps the wait.
    [Fact]
    public void Moving_during_the_wind_up_drops_the_ball_and_the_wait()
    {
        var w = Room();
        w.Submit(new Attack(Spot));
        Launches(w, WindUp / 2);
        w.Submit(new MoveTo(Aside));

        Assert.Contains(w.DrainEvents(), e => e.Kind == EventKind.CastCancelled);
        Assert.Empty(Launches(w, SeveralWaits));
        Assert.Equal(0, w.HeroControl.Cooldown);
        Assert.False(w.HeroControl.IsCasting);
    }

    // Breaks if a blow from the sword, ordered while winding up, waits for a ball that was given up.
    [Fact]
    public void Taking_up_the_sword_to_strike_drops_the_cast()
    {
        var w = Room(InSwordReach);
        var banshee = w.Entities.Single(e => e.IsEnemy);
        w.Submit(new Attack(Spot));
        w.Tick();
        w.Submit(new SelectWeapon(WeaponKind.Melee));
        w.Submit(new Attack(banshee.Id));

        Assert.Empty(Launches(w, SeveralWaits));
    }

    // Breaks if swapping to the fire staff turns a sword fight into a cast nobody aimed.
    [Fact]
    public void Changing_weapon_during_a_sword_fight_does_not_cast()
    {
        var w = Room(InSwordReach);
        w.Immortal = true;
        w.Submit(new SelectWeapon(WeaponKind.Melee));
        w.Submit(new Attack(w.Entities.Single(e => e.IsEnemy).Id));
        w.Tick();
        w.Submit(new SelectWeapon(WeaponKind.Fireball));

        Assert.Empty(Launches(w, SeveralWaits));
    }

    // Breaks if the sword button alone, with no blow ordered, gives up a wind-up.
    [Fact]
    public void Changing_weapon_alone_does_not_stop_the_wind_up()
    {
        var w = Room();
        w.Submit(new Attack(Spot));
        w.Tick();
        w.Submit(new SelectWeapon(WeaponKind.Melee));

        Assert.Single(Launches(w, SeveralWaits));
    }

    // Breaks if a blow stops the wind-up.
    [Fact]
    public void Being_hurt_does_not_stop_the_wind_up()
    {
        var w = Room(Striking);
        w.Submit(new Attack(Spot));

        Assert.Single(Launches(w, FirstTick + WindUp));
        Assert.True(w.Hero.Hp < w.Hero.MaxHp, "she struck him while he wound up");
    }

    // Breaks if the ball goes where the enemy stood when the order was given.
    [Fact]
    public void A_cast_at_an_enemy_goes_where_it_stands_when_the_ball_leaves()
    {
        var w = Room(Approaching);
        var banshee = w.Entities.Single(e => e.IsEnemy);
        var atOrder = banshee.Pos;
        w.Submit(new Attack(banshee.Id));
        Launches(w, FirstTick + WindUp);

        var ball = w.Fireballs.Single();
        Assert.NotEqual(atOrder.X, banshee.Pos.X); // she came closer meanwhile
        Assert.Equal(banshee.Pos.X, ball.Target.X, 0.1f); // one step of hers since the launch
    }
}
