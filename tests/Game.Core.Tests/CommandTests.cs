using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests;

public class CommandTests
{
    static TileMap Room() => TestWorlds.Map(TestWorlds.OpenRoom(24, 6));
    static readonly Vec3 Hero = new(1.5f, 0f, 2.5f);
    /// <summary>Long enough to be on the way, far too short to arrive.</summary>
    const int TicksUnderWay = 5;

    static int Run(World w, int ticks, System.Func<World, bool>? until = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            w.Tick();
            if (until != null && until(w)) return i + 1;
        }
        return ticks;
    }

    [Fact]
    public void Attacking_from_out_of_range_moves_first_then_attacks()
    {
        // The banshee is beyond her aggro range, so she stays put while the hero walks up.
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(15.5f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        Assert.True(w.Submit(new Attack(b.Id)).Accepted);

        w.Tick();
        Assert.True(w.Hero.Pos.X > Hero.X, "the hero should have started walking");
        Assert.Equal(b.MaxHp, b.Hp); // nothing hit yet

        int firstHit = Run(w, 400, x => b.Hp < b.MaxHp);
        Assert.True(b.Hp < b.MaxHp, "the banshee should eventually be hit");
        Assert.True(firstHit > 30, "walking ~13 tiles takes a while before the first hit");
        float dx = b.Pos.X - w.Hero.Pos.X, dz = b.Pos.Z - w.Hero.Pos.Z;
        Assert.True(System.MathF.Sqrt(dx * dx + dz * dz) <= TestBalance.Shipped.Sword.Range + 0.05f);
    }

    [Fact]
    public void Attacking_in_range_acts_without_moving()
    {
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(2.3f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new Attack(b.Id));
        Run(w, 3);
        Assert.Equal(Hero.X, w.Hero.Pos.X, 3);
        Assert.True(b.Hp < b.MaxHp);
    }

    [Fact]
    public void A_new_command_cancels_the_old_one()
    {
        var w = TestWorlds.World(Room(), new Vec3(10.5f, 0f, 2.5f));
        w.Submit(new MoveTo(new Vec3(22.5f, 0f, 2.5f)));
        Run(w, 10);
        float afterEast = w.Hero.Pos.X;
        Assert.True(afterEast > 10.5f);

        Assert.True(w.Submit(new MoveTo(new Vec3(2.5f, 0f, 2.5f))).Accepted);
        Run(w, 10);
        Assert.True(w.Hero.Pos.X < afterEast, "the hero turned round and heads west");
        Run(w, 300);
        Assert.Equal(2.5f, w.Hero.Pos.X, 2);
        Assert.Equal(CommandOrder.None, w.HeroControl.Order);
    }

    [Fact]
    public void A_move_cancels_an_attack_in_progress()
    {
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(15.5f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new Attack(b.Id));
        Run(w, 20);
        w.Submit(new MoveTo(new Vec3(1.5f, 0f, 2.5f)));
        Run(w, 400);
        Assert.Equal(b.MaxHp, b.Hp); // she was never reached
        Assert.Equal(1.5f, w.Hero.Pos.X, 2);
    }

    [Fact]
    public void A_rejected_command_does_not_cancel_the_current_one()
    {
        var map = TestWorlds.Map("......", ".####.", ".#..#.", ".####.", "......");
        var w = TestWorlds.World(map, new Vec3(0.5f, 0f, 0.5f));
        Assert.True(w.Submit(new MoveTo(new Vec3(5.5f, 0f, 0.5f))).Accepted);
        Assert.False(w.Submit(new MoveTo(new Vec3(2.5f, 0f, 2.5f))).Accepted); // sealed pocket
        Assert.Equal(CommandOrder.Move, w.HeroControl.Order);
    }

    // Breaks if a change of weapon stops a walk.
    [Fact]
    public void Selecting_a_weapon_keeps_the_current_order()
    {
        var w = TestWorlds.World(Room(), Hero);
        w.Submit(new MoveTo(new Vec3(20.5f, 0f, 2.5f)));
        Run(w, TicksUnderWay);
        Assert.True(w.Submit(new SelectWeapon(WeaponKind.Fireball)).Accepted);
        Assert.Equal(WeaponKind.Fireball, w.HeroControl.Weapon);
        float atSwap = w.Hero.Pos.X;
        Run(w, TicksUnderWay);
        Assert.Equal(CommandOrder.Move, w.HeroControl.Order);
        Assert.True(w.Hero.Pos.X > atSwap, "he should still be walking");
    }

    /// <summary>A sword attack on a banshee so far off that the hero is still on his way to it.</summary>
    static World WalkingToAttack()
    {
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(15.5f, 0.5f, 2.5f) });
        w.Submit(new Attack(w.Entities.Single(e => e.IsEnemy).Id));
        Run(w, TicksUnderWay);
        Assert.True(w.Hero.IsMoving, "he should be walking to it");
        return w;
    }

    // Breaks if the dropped attack leaves the walker running: he stands still and the walk animation plays on.
    [Fact]
    public void Changing_weapon_on_the_way_to_an_attack_stops_the_hero()
    {
        var w = WalkingToAttack();
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        Assert.Equal(CommandOrder.None, w.HeroControl.Order);
        Assert.False(w.Hero.IsMoving);
    }

    // Breaks if pressing the button of the weapon already in hand drops the attack.
    [Fact]
    public void Selecting_the_weapon_in_hand_leaves_the_attack_going()
    {
        var w = WalkingToAttack();
        w.Submit(new SelectWeapon(WeaponKind.Melee));
        Assert.Equal(CommandOrder.Attack, w.HeroControl.Order);
        Assert.True(w.Hero.IsMoving);
    }

    [Fact]
    public void Open_chest_walks_into_range_then_opens_it_once()
    {
        var w = TestWorlds.World(Room(), Hero, chests: [new Vec3(12.5f, 0f, 2.5f)]);
        var chest = w.Entities.First(e => e.Kind == EntityKind.Chest);
        Assert.True(w.Submit(new OpenChest(chest.Id)).Accepted);
        w.Tick();
        Assert.False(chest.IsOpened);
        Run(w, 300, x => chest.IsOpened);
        Assert.True(chest.IsOpened);
        Assert.Equal(1, w.DrainEvents().Count(e => e.Kind == EventKind.ChestOpened));

        Assert.False(w.Submit(new OpenChest(chest.Id)).Accepted, "a chest opens once");
        Run(w, 30);
        Assert.DoesNotContain(w.DrainEvents(), e => e.Kind == EventKind.ChestOpened);
    }

    [Fact]
    public void Fireball_walks_into_range_then_fires_and_kills_the_banshee()
    {
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(15.5f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        Assert.True(w.Submit(new Attack(b.Id)).Accepted);
        const int mostCasts = 5; // one order, one ball
        const int ticksPerCast = 5 * GameConfig.TickRate; // past the wait, the wind-up and the ball's flight
        for (int cast = 0; cast < mostCasts && b.IsAlive; cast++)
        {
            w.Submit(new Attack(b.Id));
            Run(w, ticksPerCast, x => !b.IsAlive);
        }
        Assert.Equal(BrainState.Dead, b.Brain!.State);
        Assert.Contains(w.DrainEvents(), e => e.Kind == EventKind.EntityDied && e.EntityId == b.Id);
    }

    [Fact]
    public void Fireball_at_empty_floor_is_allowed_and_lands()
    {
        var w = TestWorlds.World(Room(), Hero);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        Assert.True(w.Submit(new Attack(new Vec3(6.5f, 0f, 2.5f))).Accepted);
        Run(w, 120);
        Assert.Contains(w.DrainEvents(), e => e.Kind == EventKind.FireballLanded);
    }

    [Fact]
    public void Melee_at_empty_floor_is_rejected()
    {
        var w = TestWorlds.World(Room(), Hero);
        Assert.False(w.Submit(new Attack(new Vec3(6.5f, 0f, 2.5f))).Accepted);
    }

    [Fact]
    public void Fireball_into_a_wall_does_no_damage()
    {
        var map = TestWorlds.Map("..........", "....T.....", "..........");
        var w = TestWorlds.World(map, new Vec3(1.5f, 0f, 1.5f), banshees: new[] { new Vec3(8.5f, 0.5f, 1.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(b.Id));
        Run(w, 5); // fires almost at once: she is 7 tiles away, in range
        Run(w, 100, x => false);
        Assert.Contains(w.DrainEvents(), e => e.Kind == EventKind.FireballHitWall);
        Assert.Equal(b.MaxHp, b.Hp);
    }

    [Fact]
    public void The_banshee_approaches_attacks_takes_damage_and_dies()
    {
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(6.5f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        Run(w, 400, x => w.Hero.Hp < w.Hero.MaxHp);
        Assert.True(w.Hero.Hp < w.Hero.MaxHp, "she came and hit the hero");
        Assert.Equal(0.5f, b.Pos.Y, 3); // she floats

        w.Submit(new Attack(b.Id));
        Run(w, 600, x => b.Brain!.State == BrainState.Dead);
        Assert.Equal(BrainState.Dead, b.Brain!.State);
        Assert.True(w.Hero.Hp > 0);
    }
}
