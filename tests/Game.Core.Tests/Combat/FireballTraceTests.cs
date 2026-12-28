using System.Linq;
using Game.Core.Combat;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Combat;

public class FireballTraceTests
{
    // Hero fires along row z=1 from x=0.5 to x=8.5 (8 tiles). The wall is in column 4, about half way.
    static TileMap MapWithWall(char wall) => TestWorlds.Map("..........", "....W.....".Replace('W', wall), "..........");

    static readonly Vec3 From = new(0.5f, 1.2f, 1.5f);
    static readonly Vec3 To = new(8.5f, 0f, 1.5f);

    [Fact]
    public void Clears_a_low_wall()
    {
        var r = FireballTrace.Trace(MapWithWall('l'), From, To, apex: 2f);
        Assert.Equal(FireballOutcome.Landed, r.Outcome);
        Assert.Equal(To.X, r.Impact.X, 3);
    }

    [Fact]
    public void Hits_a_high_wall()
    {
        var r = FireballTrace.Trace(MapWithWall('H'), From, To, apex: 2f);
        Assert.Equal(FireballOutcome.HitWall, r.Outcome);
        Assert.Equal(4, r.WallTileX);
        Assert.Equal(1, r.WallTileZ);
        Assert.InRange(r.Impact.X, 4f, 5f);
        Assert.True(r.Impact.Y < 3f + 0.001f);
    }

    [Fact]
    public void Hits_a_wall_when_the_arc_is_too_flat()
    {
        // The same wall that a lob clears (height 1.0) stops a flat shot.
        Assert.Equal(FireballOutcome.Landed, FireballTrace.Trace(MapWithWall('m'), From, To, apex: 2f).Outcome);
        var flat = FireballTrace.Trace(MapWithWall('m'), From, To, apex: 0f);
        Assert.Equal(FireballOutcome.HitWall, flat.Outcome);
        Assert.Equal(4, flat.WallTileX);
    }

    [Fact]
    public void Hits_the_first_wall_along_the_path()
    {
        var map = TestWorlds.Map("..........", "..H.H.....", "..........");
        var r = FireballTrace.Trace(map, From, To, apex: 1f);
        Assert.Equal(FireballOutcome.HitWall, r.Outcome);
        Assert.Equal(2, r.WallTileX);
    }

    [Fact]
    public void Diagonal_shot_hits_a_wall_it_crosses()
    {
        var map = TestWorlds.Map("........", "........", "..H.....", "........", "........");
        var r = FireballTrace.Trace(map, new Vec3(0.5f, 1.2f, 0.5f), new Vec3(5.5f, 0f, 4.5f), apex: 1f);
        Assert.Equal(FireballOutcome.HitWall, r.Outcome);
        Assert.Equal(2, r.WallTileX);
        Assert.Equal(2, r.WallTileZ);
    }

    [Fact]
    public void The_arc_height_is_a_parabola_between_launch_and_target()
    {
        Assert.Equal(1.2f, FireballTrace.HeightAt(From, To, 2f, 0f), 4);
        Assert.Equal(0f, FireballTrace.HeightAt(From, To, 2f, 1f), 4);
        Assert.Equal(0.6f + 2f, FireballTrace.HeightAt(From, To, 2f, 0.5f), 4);
    }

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
}
