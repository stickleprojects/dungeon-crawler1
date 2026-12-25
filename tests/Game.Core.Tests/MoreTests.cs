using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests;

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

public class MoreCommandTests
{
    static TileMap Room() => TestWorlds.Map(TestWorlds.OpenRoom(24, 6));
    static void Run(World w, int ticks) { for (int i = 0; i < ticks; i++) w.Tick(); }

    [Fact]
    public void A_move_then_an_attack_replaces_the_move()
    {
        var w = TestWorlds.World(Room(), new Vec3(10.5f, 0f, 2.5f), banshees: new[] { new Vec3(10.5f, 0.5f, 5.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new MoveTo(new Vec3(22.5f, 0f, 2.5f)));
        Run(w, 5);
        Assert.True(w.Submit(new Attack(b.Id)).Accepted);
        Assert.Equal(CommandOrder.Attack, w.Hero.Order);
        Run(w, 200);
        Assert.True(w.Hero.Pos.X < 16f, "the hero went for the banshee, not to the far east end");
    }

    [Fact]
    public void An_attack_on_one_banshee_is_replaced_by_an_attack_on_another()
    {
        var w = TestWorlds.World(Room(), new Vec3(12.5f, 0f, 2.5f),
            banshees: new[] { new Vec3(2.5f, 0.5f, 2.5f), new Vec3(22.5f, 0.5f, 2.5f) });
        var west = w.Entities[1]; var east = w.Entities[2];
        w.Submit(new Attack(west.Id));
        Run(w, 10);
        Assert.True(w.Hero.Pos.X < 12.5f);
        w.Submit(new Attack(east.Id));
        Assert.Equal(east.Id, w.Hero.OrderTargetId);
        Run(w, 20);
        Assert.True(w.Hero.Pos.X > 12.5f - 0.5f, "the hero turned round and walks east");
    }

    [Fact]
    public void Opening_a_chest_replaces_a_move_and_a_move_replaces_opening()
    {
        var w = TestWorlds.World(Room(), new Vec3(10.5f, 0f, 2.5f), chests: [new Vec3(20.5f, 0f, 2.5f)]);
        w.Submit(new MoveTo(new Vec3(2.5f, 0f, 2.5f)));
        Run(w, 5);
        Assert.True(w.Submit(new OpenChest(1)).Accepted);
        Assert.Equal(CommandOrder.OpenChest, w.Hero.Order);
        Run(w, 10);
        Assert.True(w.Hero.Pos.X > 10.5f, "walking to the chest, not to the west end");

        w.Submit(new MoveTo(new Vec3(5.5f, 0f, 2.5f)));
        Run(w, 400);
        Assert.False(w.Entities[1].Opened);
        Assert.Equal(5.5f, w.Hero.Pos.X, 2);
    }
}

public class WallReachTests
{
    // A wall in column 3 with a gap only in row 0. Hero and banshee are 1.1 tiles apart through it.
    static TileMap Wall() => TestWorlds.Map("...m..", "...m..", "...m..", "...m..", "...m..");

    static (World w, Entity b) Setup()
    {
        var map = TestWorlds.Map("......", "...m..", "...m..", "...m..", "...m..");
        var w = TestWorlds.World(map, new Vec3(2.95f, 0f, 2.5f), banshees: new[] { new Vec3(4.05f, 0.5f, 2.5f) });
        return (w, w.Entities.First(e => e.Kind == EntityKind.Banshee));
    }

    [Fact]
    public void Melee_does_not_reach_through_a_wall()
    {
        var (w, b) = Setup();
        Assert.True(w.Submit(new Attack(b.Id)).Accepted); // she can be reached the long way round
        for (int i = 0; i < 400 && b.Hp == b.MaxHp; i++)
        {
            w.Tick();
            if (b.Hp < b.MaxHp) Assert.True(w.Map.LineClear(w.Hero.Pos.X, w.Hero.Pos.Z, b.Pos.X, b.Pos.Z), "hit through the wall");
        }
        Assert.True(b.Hp < b.MaxHp);
    }

    [Fact]
    public void A_banshee_does_not_hit_through_a_wall()
    {
        var (w, _) = Setup();
        for (int i = 0; i < 400 && w.Hero.Hp == w.Hero.MaxHp; i++) w.Tick();
        Assert.True(w.Hero.Hp < w.Hero.MaxHp, "she should come round and hit the hero");
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        Assert.True(w.Map.LineClear(w.Hero.Pos.X, w.Hero.Pos.Z, b.Pos.X, b.Pos.Z), "she hit through the wall");
    }

    [Fact]
    public void A_chest_does_not_open_through_a_wall()
    {
        var map = TestWorlds.Map("......", "...m..", "...m..", "...m..", "...m..");
        var w = TestWorlds.World(map, new Vec3(2.95f, 0f, 2.5f), chests: [new Vec3(4.05f, 0f, 2.5f)]);
        Assert.True(w.Submit(new OpenChest(1)).Accepted);
        w.Tick();
        Assert.False(w.Entities[1].Opened);
        for (int i = 0; i < 400 && !w.Entities[1].Opened; i++) w.Tick();
        Assert.True(w.Entities[1].Opened);
        Assert.True(w.Map.LineClear(w.Hero.Pos.X, w.Hero.Pos.Z, 4.05f, 2.5f));
    }

    [Fact]
    public void Line_clear_basics()
    {
        var map = Wall();
        Assert.True(map.LineClear(0.5f, 0.5f, 2.5f, 4.5f));
        Assert.False(map.LineClear(2.9f, 2.5f, 4.1f, 2.5f));
        Assert.True(map.LineClear(2.5f, 2.5f, 2.5f, 2.5f));
    }
}
