using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests.Combat;

public class MoreFireballTests
{
    static readonly Vec3 Floor = new(0f, 0f, 0f);

    [Fact]
    public void Shot_to_the_left_hits_a_wall_it_crosses()
    {
        var map = TestWorlds.Map("..........", "....H.....", "..........");
        var r = FireballTrace.Trace(map, new Vec3(8.5f, 1.2f, 1.5f), new Vec3(0.5f, 0f, 1.5f), 2f);
        Assert.Equal(FireballOutcome.HitWall, r.Outcome);
        Assert.Equal(4, r.WallTileX);
        Assert.InRange(r.Impact.X, 4f, 5f);
    }

    [Theory]
    [InlineData(true)]  // towards +z
    [InlineData(false)] // towards -z
    public void Shot_straight_along_z_hits_a_wall_and_clears_a_low_one(bool forward)
    {
        // A 3-wide, 10-deep map; the wall is in row 4, the shot runs along column 1 (dx == 0).
        string[] Rows(char wall) => Enumerable.Range(0, 10).Select(z => z == 4 ? ".%." .Replace('%', wall) : "...").ToArray();
        Vec3 a = new(1.5f, 1.2f, 0.5f), b = new(1.5f, 0f, 8.5f);
        if (!forward) (a, b) = (new Vec3(1.5f, 1.2f, 8.5f), new Vec3(1.5f, 0f, 0.5f));
        var high = FireballTrace.Trace(TestWorlds.Map(Rows('H')), a, b, 2f);
        Assert.Equal(FireballOutcome.HitWall, high.Outcome);
        Assert.Equal(4, high.WallTileZ);
        Assert.Equal(FireballOutcome.Landed, FireballTrace.Trace(TestWorlds.Map(Rows('l')), a, b, 2f).Outcome);
    }

    [Fact]
    public void A_wall_next_to_the_target_is_hit_on_the_way_down()
    {
        // The ball is above the wall when it enters tile 7 but has dropped below it before it leaves.
        var map = TestWorlds.Map("..........", ".......m..", "..........");
        var r = FireballTrace.Trace(map, new Vec3(0.5f, 1.2f, 1.5f), new Vec3(8.5f, 0f, 1.5f), 2f);
        Assert.Equal(FireballOutcome.HitWall, r.Outcome);
        Assert.Equal(7, r.WallTileX);
        Assert.InRange(r.Impact.X, 7.5f, 8f); // part way through the tile, where it drops below 1.0
        Assert.Equal(1f, r.Impact.Y, 2);
    }

    [Fact]
    public void A_wall_right_next_to_the_launch_point_is_hit_on_the_way_in()
    {
        var map = TestWorlds.Map("..........", ".T........", "..........");
        var r = FireballTrace.Trace(map, new Vec3(0.5f, 1.2f, 1.5f), new Vec3(8.5f, 0f, 1.5f), 2f);
        Assert.Equal(FireballOutcome.HitWall, r.Outcome);
        Assert.Equal(1, r.WallTileX);
    }

    [Fact]
    public void A_shot_at_a_target_standing_on_a_wall_tile_hits_that_wall()
    {
        var map = TestWorlds.Map("....", ".##.", "....");
        var r = FireballTrace.Trace(map, new Vec3(0.5f, 1.2f, 0.5f), new Vec3(1.5f, 0f, 1.5f), 1f);
        Assert.Equal(FireballOutcome.HitWall, r.Outcome);
    }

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

    [Fact]
    public void Splash_hurts_a_banshee_near_the_landing_point_but_not_the_hero()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(14, 5));
        var w = TestWorlds.World(map, new Vec3(1.5f, 0f, 2.5f), banshees: new[] { new Vec3(11.5f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(new Vec3(11.0f, 0f, 2.5f))); // near, not on, her: aimed at the floor
        for (int i = 0; i < 120; i++) w.Tick();
        Assert.True(b.Hp < b.MaxHp, "she was within the splash radius");
        Assert.Equal(w.Hero.MaxHp, w.Hero.Hp);
    }
}
