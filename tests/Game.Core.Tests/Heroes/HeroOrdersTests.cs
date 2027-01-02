using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;
using static Game.Core.Tests.Support.TestWorlds;

namespace Game.Core.Tests.Heroes;

public class HeroOrdersTests
{
    static TileMap Room() => TestWorlds.Map(TestWorlds.OpenRoom(24, 6));
    static readonly Vec3 Hero = new(1.5f, 0f, 2.5f);
    /// <summary>Long enough to be on the way, far too short to arrive.</summary>
    const int TicksUnderWay = 5;

    // Breaks if the client is told he can walk onto lava or into a wall, or cannot walk on plain floor.
    [Theory]
    [InlineData('.', true)]
    [InlineData('~', false)]
    [InlineData('#', false)]
    public void The_hero_can_stand_on_floor_but_not_on_lava_or_a_wall(char tile, bool canEnter)
    {
        var w = TestWorlds.World(TestWorlds.Map($".{tile}"), new Vec3(TileMap.TileCentre, 0f, TileMap.TileCentre));

        Assert.Equal(canEnter, w.HeroCanEnter(new Vec3(1f + TileMap.TileCentre, 0f, TileMap.TileCentre)));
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

        int firstHit = Advance(w, 400, x => b.Hp < b.MaxHp);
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
        Advance(w, 3);
        Assert.Equal(Hero.X, w.Hero.Pos.X, 3);
        Assert.True(b.Hp < b.MaxHp);
    }

    [Fact]
    public void A_new_command_cancels_the_old_one()
    {
        var w = TestWorlds.World(Room(), new Vec3(10.5f, 0f, 2.5f));
        w.Submit(new MoveTo(new Vec3(22.5f, 0f, 2.5f)));
        Advance(w, 10);
        float afterEast = w.Hero.Pos.X;
        Assert.True(afterEast > 10.5f);

        Assert.True(w.Submit(new MoveTo(new Vec3(2.5f, 0f, 2.5f))).Accepted);
        Advance(w, 10);
        Assert.True(w.Hero.Pos.X < afterEast, "the hero turned round and heads west");
        Advance(w, 300);
        Assert.Equal(2.5f, w.Hero.Pos.X, 2);
        Assert.Equal(CommandOrder.None, w.HeroControl.Order);
    }

    [Fact]
    public void A_move_cancels_an_attack_in_progress()
    {
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(15.5f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new Attack(b.Id));
        Advance(w, 20);
        w.Submit(new MoveTo(new Vec3(1.5f, 0f, 2.5f)));
        Advance(w, 400);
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
        Advance(w, TicksUnderWay);
        Assert.True(w.Submit(new SelectWeapon(WeaponKind.Fireball)).Accepted);
        Assert.Equal(WeaponKind.Fireball, w.HeroControl.Weapon);
        float atSwap = w.Hero.Pos.X;
        Advance(w, TicksUnderWay);
        Assert.Equal(CommandOrder.Move, w.HeroControl.Order);
        Assert.True(w.Hero.Pos.X > atSwap, "he should still be walking");
    }

    /// <summary>A sword attack on a banshee so far off that the hero is still on his way to it.</summary>
    static World WalkingToAttack()
    {
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(15.5f, 0.5f, 2.5f) });
        w.Submit(new Attack(w.Entities.Single(e => e.IsEnemy).Id));
        Advance(w, TicksUnderWay);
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
        Advance(w, 300, x => chest.IsOpened);
        Assert.True(chest.IsOpened);
        Assert.Equal(1, w.DrainEvents().Count(e => e.Kind == EventKind.ChestOpened));

        Assert.False(w.Submit(new OpenChest(chest.Id)).Accepted, "a chest opens once");
        Advance(w, 30);
        Assert.DoesNotContain(w.DrainEvents(), e => e.Kind == EventKind.ChestOpened);
    }

    [Fact]
    public void Fireball_after_fireball_kills_the_banshee()
    {
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(6.5f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        Assert.True(w.Submit(new Attack(b.Id)).Accepted);
        const int mostCasts = 5; // one order, one ball
        const int ticksPerCast = 5 * GameConfig.TickRate; // past the wait, the wind-up and the ball's flight
        for (int cast = 0; cast < mostCasts && b.IsAlive; cast++)
        {
            w.Submit(new Attack(b.Id));
            Advance(w, ticksPerCast, x => !b.IsAlive);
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
        Advance(w, 120);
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
        Advance(w, 5); // fires almost at once: she is 7 tiles away, in range
        Advance(w, 100, x => false);
        Assert.Contains(w.DrainEvents(), e => e.Kind == EventKind.FireballHitWall);
        Assert.Equal(b.MaxHp, b.Hp);
    }

    [Fact]
    public void A_move_then_an_attack_replaces_the_move()
    {
        var w = TestWorlds.World(Room(), new Vec3(10.5f, 0f, 2.5f), banshees: new[] { new Vec3(10.5f, 0.5f, 5.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new MoveTo(new Vec3(22.5f, 0f, 2.5f)));
        Advance(w, 5);
        Assert.True(w.Submit(new Attack(b.Id)).Accepted);
        Assert.Equal(CommandOrder.Attack, w.HeroControl.Order);
        Advance(w, 200);
        Assert.True(w.Hero.Pos.X < 16f, "the hero went for the banshee, not to the far east end");
    }

    [Fact]
    public void An_attack_on_one_banshee_is_replaced_by_an_attack_on_another()
    {
        var w = TestWorlds.World(Room(), new Vec3(12.5f, 0f, 2.5f),
            banshees: new[] { new Vec3(2.5f, 0.5f, 2.5f), new Vec3(22.5f, 0.5f, 2.5f) });
        var west = w.Entities[1]; var east = w.Entities[2];
        w.Submit(new Attack(west.Id));
        Advance(w, 10);
        Assert.True(w.Hero.Pos.X < 12.5f);
        w.Submit(new Attack(east.Id));
        Assert.Equal(east.Id, w.HeroControl.OrderTargetId);
        Advance(w, 20);
        Assert.True(w.Hero.Pos.X > 12.5f - 0.5f, "the hero turned round and walks east");
    }

    [Fact]
    public void Opening_a_chest_replaces_a_move_and_a_move_replaces_opening()
    {
        var w = TestWorlds.World(Room(), new Vec3(10.5f, 0f, 2.5f), chests: [new Vec3(20.5f, 0f, 2.5f)]);
        w.Submit(new MoveTo(new Vec3(2.5f, 0f, 2.5f)));
        Advance(w, 5);
        Assert.True(w.Submit(new OpenChest(EntityId.From(1))).Accepted);
        Assert.Equal(CommandOrder.OpenChest, w.HeroControl.Order);
        Advance(w, 10);
        Assert.True(w.Hero.Pos.X > 10.5f, "walking to the chest, not to the west end");

        w.Submit(new MoveTo(new Vec3(5.5f, 0f, 2.5f)));
        Advance(w, 400);
        Assert.False(w.Entities[1].IsOpened);
        Assert.Equal(5.5f, w.Hero.Pos.X, 2);
    }

    static World SwordOnly() => new(new WorldSetup(Room(), 1, Hero, [], [], TestBalance.Shipped) { SwordOnly = true });

    // Breaks if a hero without the staff can take it in hand, and so cast.
    [Fact]
    public void Without_the_staff_the_fireball_cannot_be_chosen_or_cast()
    {
        var w = SwordOnly();

        var chosen = w.Submit(new SelectWeapon(WeaponKind.Fireball));
        var cast = w.Submit(new Attack(new Vec3(5.5f, 0f, 2.5f)));
        var events = TestWorlds.Run(w, GameConfig.TickRate * 2);

        Assert.Equal("no fire staff", chosen.Reason);
        Assert.False(cast.Accepted);
        Assert.Equal(WeaponKind.Melee, w.HeroControl.Weapon);
        Assert.DoesNotContain(events, e => e.Kind is EventKind.CastStarted or EventKind.FireballLaunched);
    }

    // Breaks if the sword is taken from a hero without the staff too.
    [Fact]
    public void Without_the_staff_the_sword_can_still_be_chosen()
    {
        Assert.True(SwordOnly().Submit(new SelectWeapon(WeaponKind.Melee)).Accepted);
    }
}
