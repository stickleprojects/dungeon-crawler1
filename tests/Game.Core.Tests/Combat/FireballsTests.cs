using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>Fireballs in a world: where one comes down and whom it hurts.</summary>
public class FireballsTests
{
    [Fact]
    public void Preview_matches_what_a_real_shot_does()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(12, 3));
        var w = TestWorlds.World(map, new Vec3(1.5f, 0f, 1.5f));
        var target = new Vec3(9.5f, 0f, 1.5f);
        var preview = w.PreviewFireball(target);
        Assert.Equal(FireballOutcome.Landed, preview.Outcome);

        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(target));
        for (int i = 0; i < 90; i++) w.Tick();
        var landed = w.DrainEvents().Single(e => e.Kind == EventKind.FireballLanded);
        Assert.Equal(preview.Impact.X, landed.Pos.X, 3);
        Assert.Equal(preview.Impact.Z, landed.Pos.Z, 3);

        var walled = TestWorlds.World(TestWorlds.Map("............", "....T.......", "............"), new Vec3(1.5f, 0f, 1.5f));
        Assert.Equal(FireballOutcome.HitWall, walled.PreviewFireball(target).Outcome);
    }

    [Fact]
    public void The_real_arc_rule_lets_a_long_lob_clear_a_low_wall_but_not_a_high_one()
    {
        // Uses GameConfig.FireballApex, as the game does, instead of a hand-picked apex.
        TileMap M(char c) => TestWorlds.Map("............", "....%.......".Replace('%', c), "............");
        var low = TestWorlds.World(M('l'), new Vec3(1.5f, 0f, 1.5f)).PreviewFireball(new Vec3(9.5f, 0f, 1.5f));
        var high = TestWorlds.World(M('T'), new Vec3(1.5f, 0f, 1.5f)).PreviewFireball(new Vec3(9.5f, 0f, 1.5f));
        Assert.Equal(FireballOutcome.Landed, low.Outcome);
        Assert.Equal(FireballOutcome.HitWall, high.Outcome);
    }

    static readonly Vec3 Corner = new(1.5f, 0f, 1.5f);
    /// <summary>Well out of range of <see cref="Corner"/>, off both axes so that each is cut short.</summary>
    static readonly Vec3 FarOff = new(17.5f, 0f, 13.5f);
    const int BigRoom = 20;

    static World InBigRoom(params Vec3[] banshees)
    {
        var w = TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(BigRoom, BigRoom)), Corner, banshees: banshees);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        return w;
    }

    /// <summary>The point at the end of the hero's range on the way from <see cref="Corner"/> to <see cref="FarOff"/>.</summary>
    static Vec3 EndOfReach(World w)
    {
        float share = w.Balance.Fireball.Range / Corner.GroundDistanceTo(FarOff);
        return new Vec3(Corner.X + (FarOff.X - Corner.X) * share, 0f, Corner.Z + (FarOff.Z - Corner.Z) * share);
    }

    static void AssertAt(Vec3 expected, Vec3 actual)
    {
        Assert.Equal(expected.X, actual.X, 3);
        Assert.Equal(expected.Y, actual.Y, 3);
        Assert.Equal(expected.Z, actual.Z, 3);
    }

    static Fireball CastUntilTheBallLeaves(World w, Attack order)
    {
        Assert.True(w.Submit(order).Accepted);
        TestWorlds.Advance(w, 2 * w.Balance.Fireball.WindUpTicks, world => world.Fireballs.Count > 0);
        return Assert.Single(w.Fireballs);
    }

    // Breaks if a ball aimed too far flies the whole way, stops short on one axis only, or the hero walks before he throws.
    [Fact]
    public void A_ball_aimed_at_floor_beyond_range_falls_at_the_end_of_his_reach_and_he_stays()
    {
        var w = InBigRoom();

        var ball = CastUntilTheBallLeaves(w, new Attack(FarOff));

        AssertAt(EndOfReach(w), ball.Target);
        Assert.Equal(Corner, w.Hero.Pos);
    }

    // Breaks if an order on a monster too far off walks to it, or the ball keeps the body's height and flies on over that spot.
    [Fact]
    public void A_ball_at_a_monster_beyond_range_falls_to_the_floor_short_of_it_and_he_stays()
    {
        var w = InBigRoom(FarOff);
        var banshee = w.Entities.Single(e => e.IsEnemy);

        var ball = CastUntilTheBallLeaves(w, new Attack(banshee.Id));

        AssertAt(EndOfReach(w), ball.Target);
        Assert.Equal(Corner, w.Hero.Pos);
    }

    // Breaks if the aim shows a landing the ball cannot make.
    [Fact]
    public void The_preview_of_an_aim_beyond_range_ends_where_the_ball_lands()
    {
        var w = InBigRoom();

        var preview = w.PreviewFireball(FarOff);

        AssertAt(EndOfReach(w), preview.Impact);
        AssertAt(EndOfReach(w), w.FireballTarget(FarOff));
    }

    // Breaks if an aim he can reach is moved, height and all.
    [Fact]
    public void An_aim_within_range_is_left_where_it_is()
    {
        var w = InBigRoom();
        var body = new Vec3(4.5f, 1f, 2.5f);

        Assert.Equal(body, w.FireballTarget(body));
    }

    // Breaks if a throw still asks for a way to walk there, so a monster he cannot get to cannot be shot at.
    [Fact]
    public void A_monster_he_cannot_walk_to_can_be_shot_at_from_any_distance()
    {
        const float Deep = 14.5f; // far past the lava, and out of range
        var row = "#." + new string('~', 12) + "..#";
        var w = TestWorlds.World(TestWorlds.Map(new string('#', row.Length), row, new string('#', row.Length)), new Vec3(1.5f, 0f, 1.5f),
            banshees: new[] { new Vec3(Deep, 0f, 1.5f) });
        w.Submit(new SelectWeapon(WeaponKind.Fireball));

        Assert.True(w.Submit(new Attack(w.Entities.Single(e => e.IsEnemy).Id)).Accepted);
    }

    [Fact]
    public void Splash_hurts_a_banshee_near_the_landing_point_but_not_the_hero()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(14, 5));
        var w = TestWorlds.World(map, new Vec3(1.5f, 0f, 2.5f), banshees: new[] { new Vec3(8.4f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(new Vec3(7.9f, 0f, 2.5f))); // near, not on, her: aimed at the floor
        TestWorlds.Advance(w, 120, _ => b.Hp < b.MaxHp);
        Assert.True(b.Hp < b.MaxHp, "she was within the splash radius");
        Assert.Equal(w.Hero.MaxHp, w.Hero.Hp);
    }
}
