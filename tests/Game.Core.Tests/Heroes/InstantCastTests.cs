using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Heroes;

/// <summary>The instant cast: a ball with no wind-up at a monster, weaker than the full cast and otherwise like it.</summary>
public class InstantCastTests
{
    static readonly Vec3 Start = new(1.5f, 0f, 2.5f);
    static readonly Vec3 Spot = new(6.5f, 0f, 2.5f);
    static readonly Vec3 Near = new(5.5f, 0f, 2.5f);
    static readonly Vec3 Distant = new(20.5f, 0f, 2.5f);
    const int RoomWidth = 24, RoomDepth = 6;
    const int FirstTick = 1;
    static int SeveralWaits => 4 * Wait;
    static int WindUp => TestBalance.Shipped.Fireball.WindUpTicks;
    static int Wait => TestBalance.Shipped.Fireball.CooldownTicks;

    static World Room(Vec3 banshee, Balance? balance = null, ulong seed = 1, bool instant = true, WeaponKind weapon = WeaponKind.Fireball)
    {
        var w = new World(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(RoomWidth, RoomDepth)), seed, Start,
            new[] { new EnemyPlacement(EntityKind.Banshee, banshee) }, System.Array.Empty<Vec3>(), balance ?? TestBalance.Shipped));
        if (instant) Assert.True(w.Equip(w.Hero.Id, EquipSlot.Charm, TypeTables.InstantCastItem));
        w.Submit(new SelectWeapon(weapon));
        return w;
    }

    static Entity Banshee(World w) => w.Entities.Single(e => e.IsEnemy);

    static List<WorldEvent> Of(IEnumerable<WorldEvent> events, EventKind kind) => events.Where(e => e.Kind == kind).ToList();

    /// <summary>A balance in which the two casts cannot do the same damage, so which one threw is told by the damage.</summary>
    static Balance Damages(int instant, int full) => Balance.Parse(string.Join("\n", TestBalance.Text.Split('\n').Select(line =>
    {
        string name = line.Split('=')[0].Trim();
        if (name == BalanceKeys.FireballInstantDamageMin.Name || name == BalanceKeys.FireballInstantDamageMax.Name) return $"{name} = {instant}";
        if (name == BalanceKeys.FireballDamageMin.Name || name == BalanceKeys.FireballDamageMax.Name) return $"{name} = {full}";
        return line;
    })));

    static int DamageDone(World w) =>
        Of(TestWorlds.Run(w, SeveralWaits), EventKind.EntityDamaged).First(e => e.EntityId == Banshee(w).Id).Amount;

    // Breaks if there is a wind-up, or the order goes on throwing.
    [Fact]
    public void It_throws_one_ball_on_the_first_tick()
    {
        var w = Room(Near);
        w.Immortal = true;
        Assert.True(w.Submit(new InstantCast(Banshee(w).Id)).Accepted);

        var events = TestWorlds.Run(w, SeveralWaits);

        Assert.Equal(FirstTick, Assert.Single(Of(events, EventKind.FireballLaunched), e => e.EntityId == w.Hero.Id).Tick);
        Assert.Equal(Banshee(w).Id, Assert.Single(Of(events, EventKind.InstantCastThrown)).OtherId);
        Assert.Empty(Of(events, EventKind.CastStarted));
    }

    // Breaks if it does the full cast's damage, or the full cast does its.
    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 7)]
    public void Each_cast_does_its_own_damage(bool instant, int expected)
    {
        var w = Room(Near, Damages(instant: 2, full: 7));
        var id = Banshee(w).Id;
        Assert.True(w.Submit(instant ? new InstantCast(id) : new Attack(id)).Accepted);

        Assert.Equal(expected, DamageDone(w));
    }

    // Breaks if only one end of the damage is rolled, or the roll leaves the file's least and most.
    [Fact]
    public void Its_damage_runs_from_the_least_to_the_most()
    {
        var ball = TestBalance.Shipped.Fireball;
        var done = Enumerable.Range(1, 40).Select(seed =>
        {
            var w = Room(Near, seed: (ulong)seed);
            w.Submit(new InstantCast(Banshee(w).Id));
            return DamageDone(w);
        }).ToHashSet();

        Assert.Equal(Enumerable.Range(ball.InstantDamageMin, ball.InstantDamageSpread), done.Order());
    }

    // Breaks if the wait after it is shorter or longer than the full cast's, or a tap during it is lost.
    [Fact]
    public void A_tap_during_the_wait_is_thrown_when_the_wait_is_over()
    {
        var w = Room(Near);
        w.Immortal = true;
        w.Submit(new InstantCast(Banshee(w).Id));
        TestWorlds.Run(w, FirstTick);
        w.Submit(new InstantCast(Banshee(w).Id));

        var thrown = Of(TestWorlds.Run(w, SeveralWaits), EventKind.InstantCastThrown);

        Assert.Equal(FirstTick + Wait, Assert.Single(thrown).Tick);
    }

    // Breaks if a tap during a wind-up cancels it, or jumps the full cast's wait.
    [Fact]
    public void A_tap_during_a_wind_up_is_thrown_after_the_full_cast_and_its_wait()
    {
        var w = Room(Near);
        w.Immortal = true;
        w.Submit(new Attack(Spot));
        TestWorlds.Run(w, WindUp / 2);
        w.Submit(new InstantCast(Banshee(w).Id));

        var events = TestWorlds.Run(w, SeveralWaits);

        Assert.Empty(Of(events, EventKind.CastCancelled));
        Assert.Equal(FirstTick + Wait, Assert.Single(Of(events, EventKind.InstantCastThrown)).Tick);
    }

    // Breaks if he throws from out of range, or gives up instead of walking closer.
    [Fact]
    public void Out_of_range_he_walks_closer_and_then_throws()
    {
        var w = Room(Distant);
        w.Immortal = true;
        w.Submit(new InstantCast(Banshee(w).Id));

        TestWorlds.Advance(w, SeveralWaits, world => world.HeroControl.Order == CommandOrder.None);

        var thrown = Assert.Single(Of(w.DrainEvents(), EventKind.InstantCastThrown));
        Assert.True(thrown.Tick > FirstTick);
        Assert.True(w.Hero.Pos.X > Start.X);
        Assert.True(w.Hero.Pos.GroundDistanceTo(Banshee(w).Pos) <= TestBalance.Shipped.Fireball.Range);
    }

    // Breaks if a change of weapon leaves a throw waiting, so that the sword strikes on an order nobody gave it.
    [Fact]
    public void Taking_the_sword_drops_a_throw_still_waiting()
    {
        var w = Room(Distant);
        w.Submit(new InstantCast(Banshee(w).Id));

        w.Submit(new SelectWeapon(WeaponKind.Melee));

        Assert.Equal(CommandOrder.None, w.HeroControl.Order);
    }

    // Breaks if it can be thrown without the item, or with the sword in hand.
    [Theory]
    [InlineData(false, WeaponKind.Fireball)]
    [InlineData(true, WeaponKind.Melee)]
    public void It_is_refused_without_the_item_or_the_staff_chosen(bool instant, WeaponKind weapon)
    {
        var w = Room(Near, instant: instant, weapon: weapon);

        Assert.False(w.Submit(new InstantCast(Banshee(w).Id)).Accepted);
        Assert.Equal(CommandOrder.None, w.HeroControl.Order);
    }

    // Breaks if a chest, or a Coffer that passes for one, can be thrown at.
    [Fact]
    public void A_sleeping_coffer_cannot_be_thrown_at_and_opens_as_a_chest_does()
    {
        var w = new World(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(RoomWidth, RoomDepth)), 1, Start,
            new[] { new EnemyPlacement(EntityKind.GnashingCoffer, Spot) }, System.Array.Empty<Vec3>(), TestBalance.Shipped));
        w.Equip(w.Hero.Id, EquipSlot.Charm, TypeTables.InstantCastItem);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        var coffer = w.Entities.Single(e => e.Kind == EntityKind.GnashingCoffer);

        Assert.False(w.Submit(new InstantCast(coffer.Id)).Accepted);
        Assert.True(w.Submit(new OpenChest(coffer.Id)).Accepted);
    }

    // Breaks if the item, or an order for a quick throw, is left out of the hash.
    [Fact]
    public void The_item_and_the_waiting_throw_are_in_the_state_hash()
    {
        Assert.NotEqual(Room(Near).StateHash(), Room(Near, instant: false).StateHash());

        World quick = Room(Near), full = Room(Near);
        quick.Submit(new InstantCast(Banshee(quick).Id));
        full.Submit(new Attack(Banshee(full).Id));
        Assert.NotEqual(quick.StateHash(), full.StateHash());
    }
}
