using System.Collections.Generic;
using System.Linq;
using Game.Client.Diagnostics;
using Game.Client.Input;
using Game.Client.Rendering;
using Game.Core;
using Xunit;

namespace Game.Client.Tests.Input;

public class ViewMapTests
{
    [Fact]
    public void Centres_and_scales_like_the_present_step()
    {
        var m = new ViewMap(2340, 1056, 390, 176); // 6x, 2340 - 2340 = 0 side bars, 0 top bars
        Assert.Equal(6, m.Scale);
        var m2 = new ViewMap(1024, 704, 256, 176); // 4x -> 1024x704
        Assert.Equal(4, m2.Scale);
        Assert.Equal(0, m2.DestX);
        var m3 = new ViewMap(1100, 800, 256, 176); // 4x, 1024x704 centred
        Assert.Equal(38, m3.DestX); Assert.Equal(48, m3.DestY);
        var (ix, iy) = m3.ToInternal(38 + 8, 48 + 20);
        Assert.Equal(2f, ix); Assert.Equal(5f, iy);
    }

    [Fact]
    public void Round_trip_screen_internal()
    {
        var m = new ViewMap(2340, 1080, 390, 176);
        var (px, py) = m.ToPhysical(100.5f, 40.25f);
        var (ix, iy) = m.ToInternal(px, py);
        Assert.Equal(100.5f, ix, 3); Assert.Equal(40.25f, iy, 3);
    }
}

public class ViewMapShiftTests
{
    [Fact]
    public void Shift_and_margin_map_a_tap_back_to_the_drawn_target_pixel()
    {
        // 6x, target has a 1 px margin, picture shifted 3 px right and 2 px up on the screen
        var m = new ViewMap(2340, 1080, 390, 176, 3, -2, 1);
        // target pixel (11, 21) is drawn at screen x = (11-1)*6 + 0 + 3 = 63 .. 68, y = (21-1)*6 + 12 - 2 = 130 .. 135
        var (ix, iy) = m.ToInternal(63.5f, 130.5f);
        Assert.Equal(11, (int)ix); Assert.Equal(21, (int)iy);
        var (ix2, _) = m.ToInternal(62.5f, 130.5f); // one physical pixel left of it is the previous target pixel
        Assert.Equal(10, (int)ix2);
        var (px, py) = m.ToPhysical(11f, 21f);
        Assert.Equal(63f, px, 3); Assert.Equal(130f, py, 3);
    }

    [Fact]
    public void No_shift_no_margin_is_the_old_mapping()
    {
        var a = new ViewMap(2340, 1080, 390, 176); var b = new ViewMap(2340, 1080, 390, 176, 0, 0, 0);
        Assert.Equal(a.ToInternal(500, 300), b.ToInternal(500, 300));
    }
}

public class FrameStatsTests
{
    [Fact]
    public void Counts_and_resets_per_window()
    {
        var s = new FrameStats();
        s.Add(16, 1, 0.5f); s.Add(25, 2, 1.5f); s.Add(40, 1, 0.2f);
        Assert.Equal(3, s.Frames); Assert.Equal(40, s.WorstMs); Assert.Equal(2, s.Over20); Assert.Equal(1, s.Over33);
        Assert.Equal(2, s.MaxTicks); Assert.Equal(1.5f, s.MaxCamDelta); Assert.Equal(27, s.AvgMs, 3);
        var line = s.TakeLine("x");
        Assert.Contains("FRAMES 3", line); Assert.Contains("over33 1", line);
        Assert.Equal(0, s.Frames);
    }

    [Fact]
    public void Due_after_a_second_and_nearest_torch()
    {
        var s = new FrameStats();
        for (int i = 0; i < 59; i++) s.Add(16.7, 1, 0);
        Assert.False(s.Due); s.Add(16.7, 1, 0); Assert.True(s.Due);
        Assert.Equal(5f, FrameStats.NearestDistance(0f, 0f, new[] { (3f, 4f), (10f, 0f) }), 3);
        Assert.Equal("AVG 16.7 WORST 24.1", FrameStats.Overlay(16.66, 24.1));
    }
}

public class CameraFollowTests
{
    [Fact]
    public void Tau_zero_locks_exactly()
    {
        Assert.Equal(7.25f, CameraFollow.Ease(3f, 7.25f, 1f / 60, 0f));
    }

    [Fact]
    public void Ease_moves_a_fraction_and_snaps_when_close()
    {
        float c = CameraFollow.Ease(0f, 1f, 1f / 60, 0.18f);
        Assert.InRange(c, 0.08f, 0.09f); // 1 - exp(-0.0167/0.18)
        Assert.Equal(1f, CameraFollow.Ease(0.99f, 1f, 1f / 60, 0.18f)); // within the snap distance: lands, no creep
        // a stopped target settles in finite frames, never creeping forever
        float x = 0; int n = 0; while (x != 1f && n < 1000) { x = CameraFollow.Ease(x, 1f, 1f / 60, 0.18f); n++; }
        Assert.True(n < 100);
    }

    [Fact]
    public void Lean_weight_fades_linearly_and_jumps_when_seconds_is_zero()
    {
        Assert.Equal(0.25f, CameraFollow.LeanWeight(0f, true, 0.1f, 0.4f), 4);
        Assert.Equal(0.75f, CameraFollow.LeanWeight(1f, false, 0.1f, 0.4f), 4);
        Assert.Equal(1f, CameraFollow.LeanWeight(0.9f, true, 1f, 0.4f));
        Assert.Equal(0f, CameraFollow.LeanWeight(1f, false, 0.01f, 0f));
    }
}

public class IsoTests
{
    [Theory]
    [InlineData(5.5f, 4.5f)]
    [InlineData(1f, 9f)]
    [InlineData(12.3f, 0.2f)]
    public void Floor_round_trip(float wx, float wz)
    {
        var (ix, iy) = Iso.ToInternal(wx, 0f, wz, 120f, 70f, 14f);
        var (rx, rz) = Iso.ToWorld(ix, iy, 120f, 70f, 14f);
        Assert.Equal(wx, rx, 3); Assert.Equal(wz, rz, 3);
    }
}

public class IsoWallTests
{
    // a 3-high wall on tile (5,5), floor elsewhere
    static float H(int x, int z) => x == 5 && z == 5 ? 3f : 0f;
    const float Ox = 120f, Oy = 70f, Ppu = 14f;

    [Fact]
    public void Open_floor_resolves_to_itself()
    {
        var (ix, iy) = Iso.ToInternal(3.5f, 0f, 7.5f, Ox, Oy, Ppu);
        var (x, z, wall) = Iso.ToWorldVisible(ix, iy, Ox, Oy, Ppu, H, 4f);
        Assert.False(wall); Assert.Equal(3.5f, x, 2); Assert.Equal(7.5f, z, 2);
    }

    [Fact]
    public void A_pixel_on_the_wall_face_picks_the_wall_tile_not_the_floor_behind_it()
    {
        var (ix, iy) = Iso.ToInternal(5.5f, 1.5f, 5.5f, Ox, Oy, Ppu); // middle of the wall's height
        var (x, z, wall) = Iso.ToWorldVisible(ix, iy, Ox, Oy, Ppu, H, 4f);
        Assert.True(wall); Assert.Equal(5, (int)System.MathF.Floor(x)); Assert.Equal(5, (int)System.MathF.Floor(z));
        // the old floor-only mapping lands on another tile (behind the wall)
        var (fx, fz) = Iso.ToWorld(ix, iy, Ox, Oy, Ppu);
        Assert.False((int)System.MathF.Floor(fx) == 5 && (int)System.MathF.Floor(fz) == 5);
    }

    [Fact]
    public void Floor_hidden_behind_the_wall_is_not_pickable()
    {
        var (ix, iy) = Iso.ToInternal(4.5f, 0f, 4.5f, Ox, Oy, Ppu); // directly behind the wall, covered by its sprite
        Assert.True(Iso.ToWorldVisible(ix, iy, Ox, Oy, Ppu, H, 4f).Wall);
    }

    [Fact]
    public void Floor_in_front_of_the_wall_is_still_floor()
    {
        var (ix, iy) = Iso.ToInternal(6.5f, 0f, 6.5f, Ox, Oy, Ppu);
        Assert.False(Iso.ToWorldVisible(ix, iy, Ox, Oy, Ppu, H, 4f).Wall);
    }
}

public class HitTesterTests
{
    [Fact]
    public void Enemy_beats_chest_beats_floor()
    {
        var boxes = new List<HitBox> { new(PickKind.Chest, 1, 100, 100, 20, 20), new(PickKind.Enemy, 2, 105, 90, 12, 20) };
        var h = HitTester.Pick(boxes, 110, 108, 0);
        Assert.NotNull(h); Assert.Equal(PickKind.Enemy, h!.Value.Kind);
        h = HitTester.Pick(boxes, 100.5f, 119f, 0); // only the chest
        Assert.Equal(PickKind.Chest, h!.Value.Kind);
        Assert.Null(HitTester.Pick(boxes, 50, 50, 0));
    }

    [Fact]
    public void Small_boxes_are_inflated_to_the_minimum_around_their_centre()
    {
        var boxes = new List<HitBox> { new(PickKind.Enemy, 2, 100, 100, 10, 10) }; // centre 105,105
        Assert.Null(HitTester.Pick(boxes, 120, 105, 0));          // outside without inflation
        Assert.NotNull(HitTester.Pick(boxes, 120, 105, 40));      // 40 square: 85..125
        Assert.Null(HitTester.Pick(boxes, 126, 105, 40));
        Assert.NotNull(HitTester.Pick(boxes, 105, 124.5f, 40));
    }

    [Fact]
    public void Larger_boxes_keep_their_size()
    {
        var boxes = new List<HitBox> { new(PickKind.Chest, 1, 0, 0, 100, 10) };
        Assert.NotNull(HitTester.Pick(boxes, 99, 5, 20));
        Assert.Null(HitTester.Pick(boxes, 101, 5, 20));
    }

    [Fact]
    public void Nearest_centre_wins_among_the_same_kind()
    {
        var boxes = new List<HitBox> { new(PickKind.Enemy, 5, 0, 0, 40, 40), new(PickKind.Enemy, 6, 30, 0, 40, 40) };
        Assert.Equal(6, HitTester.Pick(boxes, 45, 20, 0)!.Value.Id);
        Assert.Equal(5, HitTester.Pick(boxes, 25, 20, 0)!.Value.Id);
    }
}

public class PlayInputTests
{
    // Fake world: pixel x < 100 floor at (x/10, 0) ; x in 100..119 enemy 7; x in 120..139 chest 9; x >= 1000 button 0 (sword), >= 1100 button 1 (fire).
    static PlayInput Make() => new(
        (x, y) => x >= 1100 ? WeaponKind.Fireball : x >= 1000 ? WeaponKind.Melee : null,
        (x, y) => x is >= 100 and < 120 ? new PickResult(PickKind.Enemy, 7, x / 10f, y / 10f)
                : x is >= 120 and < 140 ? new PickResult(PickKind.Chest, 9, x / 10f, y / 10f)
                : new PickResult(PickKind.Floor, -1, x / 10f, y / 10f));

    static List<Command> Run(PlayInput p, int tick, WeaponKind w) => p.Process(tick, w);

    [Fact]
    public void Melee_floor_press_moves_at_once()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 30, 20);
        var c = Run(p, 0, WeaponKind.Melee);
        var mt = Assert.IsType<MoveTo>(Assert.Single(c));
        Assert.Equal(3f, mt.Target.X); Assert.Equal(2f, mt.Target.Z);
    }

    [Fact]
    public void Melee_enemy_and_chest_act_on_press()
    {
        var p = Make();
        p.OnPointer(PointerPhase.Down, 105, 10); p.OnPointer(PointerPhase.Up, 105, 10);
        Assert.Equal(7, Assert.IsType<Attack>(Assert.Single(Run(p, 0, WeaponKind.Melee))).TargetId);
        p.OnPointer(PointerPhase.Down, 125, 10);
        Assert.Equal(9, Assert.IsType<OpenChest>(Assert.Single(Run(p, 1, WeaponKind.Melee))).ChestId);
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

    [Fact]
    public void Fireball_tap_on_floor_moves_and_on_enemy_attacks_on_release()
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
        Assert.Equal(7, Assert.IsType<Attack>(Assert.Single(Run(p, 12, WeaponKind.Fireball))).TargetId);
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
        Assert.Equal(7, Assert.IsType<Attack>(Assert.Single(Run(p, 9, WeaponKind.Fireball))).TargetId);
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
    static PlayInput Make(System.Func<int, int, PickResult> pick) => new((x, y) => x >= 1000 ? WeaponKind.Melee : null, pick);

    [Fact]
    public void Still_finger_keeps_its_world_target_while_the_camera_moves()
    {
        float cam = 0f; // the floor point under a fixed pixel drifts as the camera follows the hero
        var p = Make((x, y) => new PickResult(PickKind.Floor, -1, x / 10f + cam, y / 10f));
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
        var p = Make((x, y) => new PickResult(PickKind.Floor, -1, x / 10f, y / 10f));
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
        var p = Make((x, y) => new PickResult(PickKind.Floor, -1, x / 10f, y / 10f));
        p.OnPointer(PointerPhase.Down, 30, 20); Assert.Single(p.Process(0, WeaponKind.Melee));
        p.OnPointer(PointerPhase.Cancel, 30, 20); p.OnPointer(PointerPhase.Move, 60, 20);
        Assert.Empty(p.Process(8, WeaponKind.Melee));
    }

    [Fact]
    public void Releasing_an_aim_over_a_weapon_button_cancels_it()
    {
        var p = Make((x, y) => new PickResult(PickKind.Floor, -1, x / 10f, y / 10f));
        p.OnPointer(PointerPhase.Down, 30, 20); p.Process(0, WeaponKind.Fireball); p.Process(8, WeaponKind.Fireball);
        p.OnPointer(PointerPhase.Move, 1050, 20); p.OnPointer(PointerPhase.Up, 1050, 20);
        Assert.Empty(p.Process(9, WeaponKind.Fireball));
        Assert.False(p.Aiming);
    }
}
