using Game.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Combat;
using Game.Client.Input;
using Xunit;

namespace Game.Client.Tests.Input;

public class HitTesterTests
{
    [Fact]
    public void Enemy_beats_chest_beats_floor()
    {
        var boxes = new List<HitBox> { new(PickKind.Chest, EntityId.From(1), 100, 100, 20, 20), new(PickKind.Enemy, EntityId.From(2), 105, 90, 12, 20) };
        var h = HitTester.Pick(boxes, 110, 108, 0);
        Assert.NotNull(h); Assert.Equal(PickKind.Enemy, h!.Value.Kind);
        h = HitTester.Pick(boxes, 100.5f, 119f, 0); // only the chest
        Assert.Equal(PickKind.Chest, h!.Value.Kind);
        Assert.Null(HitTester.Pick(boxes, 50, 50, 0));
    }

    [Fact]
    public void Small_boxes_are_inflated_to_the_minimum_around_their_centre()
    {
        var boxes = new List<HitBox> { new(PickKind.Enemy, EntityId.From(2), 100, 100, 10, 10) }; // centre 105,105
        Assert.Null(HitTester.Pick(boxes, 120, 105, 0));          // outside without inflation
        Assert.NotNull(HitTester.Pick(boxes, 120, 105, 40));      // 40 square: 85..125
        Assert.Null(HitTester.Pick(boxes, 126, 105, 40));
        Assert.NotNull(HitTester.Pick(boxes, 105, 124.5f, 40));
    }

    [Fact]
    public void Larger_boxes_keep_their_size()
    {
        var boxes = new List<HitBox> { new(PickKind.Chest, EntityId.From(1), 0, 0, 100, 10) };
        Assert.NotNull(HitTester.Pick(boxes, 99, 5, 20));
        Assert.Null(HitTester.Pick(boxes, 101, 5, 20));
    }

    [Fact]
    public void Nearest_centre_wins_among_the_same_kind()
    {
        var boxes = new List<HitBox> { new(PickKind.Enemy, EntityId.From(5), 0, 0, 40, 40), new(PickKind.Enemy, EntityId.From(6), 30, 0, 40, 40) };
        Assert.Equal(EntityId.From(6), HitTester.Pick(boxes, 45, 20, 0)!.Value.Id);
        Assert.Equal(EntityId.From(5), HitTester.Pick(boxes, 25, 20, 0)!.Value.Id);
    }
}

public class PlayInputTests
{
    // Fake world: pixel x < 100 floor at (x/10, 0) ; x in 100..119 enemy 7; x in 120..139 chest 9; x in 140..159 enemy 8 over ground the hero cannot enter; x >= 1000 button 0 (sword), >= 1100 button 1 (fire), >= 1200 torch.
    static PlayInput Make() => new(
        (x, y) => x >= 1200 ? new ToggleTorch() : x >= 1100 ? new SelectWeapon(WeaponKind.Fireball) : x >= 1000 ? new SelectWeapon(WeaponKind.Melee) : null,
        (x, y) => x is >= 100 and < 120 ? new PickResult(PickKind.Enemy, EntityId.From(7), x / 10f, y / 10f)
                : x is >= 120 and < 140 ? new PickResult(PickKind.Chest, EntityId.From(9), x / 10f, y / 10f)
                : x is >= 140 and < 160 ? new PickResult(PickKind.Enemy, EntityId.From(8), x / 10f, y / 10f) { OverBarredGround = true }
                : new PickResult(PickKind.Floor, null, x / 10f, y / 10f));

    static List<Command> Run(PlayInput p, int tick, WeaponKind w) => p.Process(tick, w);

    // Breaks if a weapon with no touch handling of its own is treated as the fire staff.
    [Fact]
    public void A_press_with_an_unknown_weapon_is_refused_by_name()
    {
        const WeaponKind unknown = (WeaponKind)int.MaxValue;
        var input = Make();
        input.OnPointer(PointerPhase.Down, 10, 10); // the floor
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => input.Process(0, unknown));
        Assert.Equal(unknown, error.ActualValue);
    }

    [Fact]
    public void Melee_floor_press_moves_at_once()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 30, 20);
        var c = Run(p, 0, WeaponKind.Melee);
        var mt = Assert.IsType<MoveTo>(Assert.Single(c));
        Assert.Equal(3f, mt.Target.X); Assert.Equal(2f, mt.Target.Z);
    }

    static List<Command> Tap(PlayInput p, int x, WeaponKind weapon, bool instantCast)
    {
        p.OnPointer(PointerPhase.Down, x, 10);
        p.OnPointer(PointerPhase.Up, x, 10);
        return p.Process(0, weapon, instantCast);
    }

    // Breaks if the quick tap does not throw at the enemy tapped, or a tap on the floor or a chest changes with it.
    [Fact]
    public void With_the_instant_cast_a_fireball_tap_on_an_enemy_throws_at_it_and_others_are_as_before()
    {
        Assert.Equal(EntityId.From(7), Assert.IsType<InstantCast>(Assert.Single(Tap(Make(), 105, WeaponKind.Fireball, instantCast: true))).TargetId);
        Assert.IsType<MoveTo>(Assert.Single(Tap(Make(), 30, WeaponKind.Fireball, instantCast: true)));
        Assert.IsType<OpenChest>(Assert.Single(Tap(Make(), 125, WeaponKind.Fireball, instantCast: true)));
        Assert.IsType<Attack>(Assert.Single(Tap(Make(), 105, WeaponKind.Melee, instantCast: true)));
    }

    // Breaks if he throws without having it.
    [Fact]
    public void Without_the_instant_cast_a_fireball_tap_on_an_enemy_only_walks() =>
        Assert.IsType<MoveTo>(Assert.Single(Tap(Make(), 105, WeaponKind.Fireball, instantCast: false)));

    // Breaks if the tap is turned into a walk Core refuses, or the instant cast is lost over lava.
    [Theory]
    [InlineData(false, typeof(Attack))]
    [InlineData(true, typeof(InstantCast))]
    public void A_fireball_tap_on_an_enemy_the_hero_cannot_walk_to_throws_at_it(bool instantCast, Type thrown) =>
        Assert.IsType(thrown, Assert.Single(Tap(Make(), 145, WeaponKind.Fireball, instantCast)));

    // Breaks if holding and releasing on an enemy gives the weak quick ball.
    [Fact]
    public void With_the_instant_cast_a_held_and_released_aim_is_still_the_full_cast()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 105, 10);
        p.Process(0, WeaponKind.Fireball, instantCast: true);
        p.OnPointer(PointerPhase.Up, 105, 10);

        Assert.Equal(EntityId.From(7), Assert.IsType<Attack>(Assert.Single(p.Process(PlayInput.HoldTicks, WeaponKind.Fireball, instantCast: true))).TargetId);
    }

    [Fact]
    public void Melee_enemy_and_chest_act_on_press()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 105, 10); p.OnPointer(PointerPhase.Up, 105, 10);
        Assert.Equal(EntityId.From(7), Assert.IsType<Attack>(Assert.Single(Run(p, 0, WeaponKind.Melee))).TargetId);
        p.OnPointer(PointerPhase.Down, 125, 10);
        Assert.Equal(EntityId.From(9), Assert.IsType<OpenChest>(Assert.Single(Run(p, 1, WeaponKind.Melee))).ChestId);
    }

    [Fact]
    public void Melee_hold_resubmits_when_the_finger_tile_changes_at_most_every_4_ticks()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 15, 15); // tile 1,1
        Assert.Single(Run(p, 0, WeaponKind.Melee));
        p.OnPointer(PointerPhase.Move, 25, 15); // tile 2,1 but only 1 tick later
        Assert.Empty(Run(p, 1, WeaponKind.Melee));
        Assert.Empty(Run(p, 3, WeaponKind.Melee));
        var c = Run(p, 4, WeaponKind.Melee);
        Assert.Equal(2.5f, Assert.IsType<MoveTo>(Assert.Single(c)).Target.X);
        p.OnPointer(PointerPhase.Move, 27, 15); // same tile 2,1: nothing
        Assert.Empty(Run(p, 9, WeaponKind.Melee));
        p.OnPointer(PointerPhase.Up, 27, 15);
        Assert.Empty(Run(p, 10, WeaponKind.Melee));
        Assert.Empty(Run(p, 20, WeaponKind.Melee));
    }

    // Breaks if a tap with the fire staff aims or attacks: he would cast when he only meant to walk.
    [Fact]
    public void Fireball_tap_walks_and_never_casts_on_floor_or_enemy()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 30, 20);
        Assert.Empty(Run(p, 0, WeaponKind.Fireball));
        Assert.False(p.Aiming);
        p.OnPointer(PointerPhase.Up, 30, 20);
        Assert.IsType<MoveTo>(Assert.Single(Run(p, 5, WeaponKind.Fireball)));
        p.OnPointer(PointerPhase.Down, 105, 10);
        Assert.Empty(Run(p, 6, WeaponKind.Fireball));
        p.OnPointer(PointerPhase.Up, 105, 10);
        Assert.IsType<MoveTo>(Assert.Single(Run(p, 12, WeaponKind.Fireball)));
    }

    [Fact]
    public void Fireball_hold_8_ticks_aims_and_release_fires_at_the_floor_point()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 30, 20);
        Assert.Empty(Run(p, 0, WeaponKind.Fireball));
        Assert.Empty(Run(p, 7, WeaponKind.Fireball)); Assert.False(p.Aiming);
        Assert.Empty(Run(p, 8, WeaponKind.Fireball)); Assert.True(p.Aiming);
        p.OnPointer(PointerPhase.Move, 50, 20);
        Assert.Empty(Run(p, 9, WeaponKind.Fireball));
        Assert.Equal(5f, p.AimPick.X);
        p.OnPointer(PointerPhase.Up, 50, 20);
        var a = Assert.IsType<Attack>(Assert.Single(Run(p, 10, WeaponKind.Fireball)));
        Assert.Null(a.TargetId); Assert.Equal(5f, a.TargetPoint!.Value.X); Assert.Equal(0f, a.TargetPoint.Value.Y);
        Assert.False(p.Aiming);
    }

    [Fact]
    public void Fireball_aim_released_over_an_enemy_attacks_the_enemy()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 30, 20);
        Run(p, 0, WeaponKind.Fireball); Run(p, 8, WeaponKind.Fireball);
        p.OnPointer(PointerPhase.Move, 110, 20); p.OnPointer(PointerPhase.Up, 110, 20);
        Assert.Equal(EntityId.From(7), Assert.IsType<Attack>(Assert.Single(Run(p, 9, WeaponKind.Fireball))).TargetId);
    }

    [Fact]
    public void Chest_press_never_aims_even_with_the_fireball()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 125, 20);
        Assert.IsType<OpenChest>(Assert.Single(Run(p, 0, WeaponKind.Fireball)));
        Run(p, 20, WeaponKind.Fireball);
        Assert.False(p.Aiming);
        p.OnPointer(PointerPhase.Up, 125, 20);
        Assert.Empty(Run(p, 21, WeaponKind.Fireball));
    }

    [Fact]
    public void Button_selects_the_weapon_and_consumes_the_press()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 1150, 20);
        var c = Run(p, 0, WeaponKind.Melee);
        Assert.Equal(WeaponKind.Fireball, Assert.IsType<SelectWeapon>(Assert.Single(c)).Weapon);
        p.OnPointer(PointerPhase.Move, 30, 20);
        Assert.Empty(Run(p, 5, WeaponKind.Fireball));
        p.OnPointer(PointerPhase.Up, 30, 20);
        Assert.Empty(Run(p, 6, WeaponKind.Fireball));
    }

    // Breaks if the torch button also moves the hero, or is taken for a weapon swap.
    [Fact]
    public void The_torch_button_only_toggles_the_torch_and_keeps_the_weapon()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 1250, 20); p.OnPointer(PointerPhase.Up, 1250, 20);
        p.OnPointer(PointerPhase.Down, 30, 20);

        var c = Run(p, 0, WeaponKind.Melee);

        Assert.Equal(new[] { typeof(ToggleTorch), typeof(MoveTo) }, c.Select(command => command.GetType()));
    }

    [Fact]
    public void Select_then_floor_press_in_the_same_tick_uses_the_new_weapon()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 1150, 20); p.OnPointer(PointerPhase.Up, 1150, 20);
        p.OnPointer(PointerPhase.Down, 30, 20);
        var c = Run(p, 0, WeaponKind.Melee);
        Assert.Single(c); // only the select; the floor press waits (fireball) for release
        Assert.IsType<SelectWeapon>(c[0]);
    }
}

public class PlayInputRobustnessTests
{
    static PlayInput Make(System.Func<int, int, PickResult> pick) => new((x, y) => x >= 1000 ? new SelectWeapon(WeaponKind.Melee) : null, pick);

    [Fact]
    public void Still_finger_keeps_its_world_target_while_the_camera_moves()
    {
        float cam = 0f; // the floor point under a fixed pixel drifts as the camera follows the hero
        var p = Make((x, y) => new PickResult(PickKind.Floor, null, x / 10f + cam, y / 10f));
        p.OnPointer(PointerPhase.Down, 30, 20);
        Assert.Single(p.Process(0, WeaponKind.Melee));
        for (int t = 1; t < 40; t++) { cam += 0.2f; Assert.Empty(p.Process(t, WeaponKind.Melee)); }
        p.OnPointer(PointerPhase.Move, 80, 20); // the finger really moved
        var c = p.Process(40, WeaponKind.Melee);
        Assert.IsType<MoveTo>(Assert.Single(c));
    }

    [Fact]
    public void Cancel_while_aiming_fires_nothing()
    {
        var p = Make((x, y) => new PickResult(PickKind.Floor, null, x / 10f, y / 10f));
        p.OnPointer(PointerPhase.Down, 30, 20); p.Process(0, WeaponKind.Fireball);
        Assert.Empty(p.Process(9, WeaponKind.Fireball)); Assert.True(p.Aiming);
        p.OnPointer(PointerPhase.Cancel, 30, 20);
        Assert.Empty(p.Process(10, WeaponKind.Fireball)); Assert.False(p.Aiming);
        p.OnPointer(PointerPhase.Up, 30, 20);
        Assert.Empty(p.Process(11, WeaponKind.Fireball));
    }

    [Fact]
    public void Cancel_stops_a_melee_hold()
    {
        var p = Make((x, y) => new PickResult(PickKind.Floor, null, x / 10f, y / 10f));
        p.OnPointer(PointerPhase.Down, 30, 20); Assert.Single(p.Process(0, WeaponKind.Melee));
        p.OnPointer(PointerPhase.Cancel, 30, 20); p.OnPointer(PointerPhase.Move, 60, 20);
        Assert.Empty(p.Process(8, WeaponKind.Melee));
    }

    [Fact]
    public void Releasing_an_aim_over_a_weapon_button_cancels_it()
    {
        var p = Make((x, y) => new PickResult(PickKind.Floor, null, x / 10f, y / 10f));
        p.OnPointer(PointerPhase.Down, 30, 20); p.Process(0, WeaponKind.Fireball); p.Process(8, WeaponKind.Fireball);
        p.OnPointer(PointerPhase.Move, 1050, 20); p.OnPointer(PointerPhase.Up, 1050, 20);
        Assert.Empty(p.Process(9, WeaponKind.Fireball));
        Assert.False(p.Aiming);
    }
}
