using Game.Core.Maps;
using System.Linq;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Movement;

public class PathfindingTests
{
    [Fact]
    public void Straight_path_in_an_open_room()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(6, 3));
        var p = Pathfinder.FindPath(map, (0, 1), (5, 1));
        Assert.True(p.Found);
        Assert.Equal(5, p.Waypoints.Count);
        Assert.Equal((5.5f, 1.5f), (p.Waypoints[^1].X, p.Waypoints[^1].Z));
    }

    [Fact]
    public void Path_goes_around_a_wall()
    {
        var map = TestWorlds.Map(
            ".....",
            "..#..",
            "..#..",
            "..#..",
            ".....");
        var p = Pathfinder.FindPath(map, (0, 2), (4, 2));
        Assert.True(p.Found);
        Assert.All(p.Waypoints, w => Assert.Equal(0f, map.WallHeightAt(w.X, w.Z)));
        Assert.Contains(p.Waypoints, w => (int)w.Z == 0 || (int)w.Z == 4); // went round the end
    }

    [Fact]
    public void Path_does_not_cut_a_wall_corner()
    {
        // From (0,0) to (1,1) the diagonal would clip the corner of the wall at (1,0).
        var open = TestWorlds.Map("..", "..");
        var blocked = TestWorlds.Map(".#", "..");
        var p = Pathfinder.FindPath(blocked, (0, 0), (1, 1));
        Assert.True(p.Found);
        Assert.Equal(2, p.Waypoints.Count);
        Assert.Equal((0.5f, 1.5f), (p.Waypoints[0].X, p.Waypoints[0].Z)); // down first, then right
        Assert.Equal((1.5f, 1.5f), (p.Waypoints[1].X, p.Waypoints[1].Z));
        Assert.True(Pathfinder.FindPath(open, (0, 0), (1, 1)).Waypoints.Count == 1); // open floor: one diagonal step
    }

    [Fact]
    public void Two_walls_touching_at_a_corner_cannot_be_squeezed_through()
    {
        var map = TestWorlds.Map(".#", "#.");
        var p = Pathfinder.FindPath(map, (0, 0), (1, 1));
        Assert.False(p.Found);
    }

    [Fact]
    public void Unreachable_target_is_reported_not_thrown()
    {
        var map = TestWorlds.Map(
            ".....",
            ".###.",
            ".#.#.",
            ".###.",
            ".....");
        var p = Pathfinder.FindPath(map, (0, 0), (2, 2));
        Assert.False(p.Found);
        Assert.Empty(p.Waypoints);
    }

    [Fact]
    public void Target_inside_a_wall_or_outside_the_map_is_unreachable()
    {
        var map = TestWorlds.Map("..#", "...");
        Assert.False(Pathfinder.FindPath(map, (0, 0), (2, 0)).Found);
        Assert.False(Pathfinder.FindPath(map, (0, 0), (9, 9)).Found);
        Assert.False(Pathfinder.FindPath(map, (0, 0), (-1, 0)).Found);
    }

    [Fact]
    public void Same_start_and_goal_is_found_with_no_steps()
    {
        var map = TestWorlds.Map("..");
        var p = Pathfinder.FindPath(map, (1, 0), (1, 0));
        Assert.True(p.Found);
        Assert.Empty(p.Waypoints);
    }

    [Fact]
    public void A_move_command_to_an_unreachable_tile_is_rejected_cleanly()
    {
        var map = TestWorlds.Map(
            ".....",
            ".###.",
            ".#.#.",
            ".###.",
            ".....");
        var w = TestWorlds.World(map, new Vec3(0.5f, 0f, 0.5f));
        var r = w.Submit(new MoveTo(new Vec3(2.5f, 0f, 2.5f)));
        Assert.False(r.Accepted);
        Assert.Equal(CommandOrder.None, w.HeroControl.Order);
        w.Tick(); // and the world carries on
    }

    // ---- slowing tiles ----

    static int MudCrossed(float hindrance, params string[] rows)
    {
        var map = TileMap.FromRows(rows).For(new Hindrances(Mud: hindrance));
        var path = Pathfinder.FindPath(map, (0, 1), (4, 1));
        Assert.True(path.Found);
        return path.Waypoints.Count(w => map.TerrainAt(w.TileX, w.TileZ) == TerrainType.Mud);
    }

    static readonly string[] MudPatch = { ".....", ".uuu.", "....." };

    // Breaks if a path wades straight through mud when going round it is quicker.
    [Fact]
    public void A_quicker_way_round_slow_tiles_is_taken() => Assert.Equal(0, MudCrossed(0.5f, MudPatch));

    // Breaks if slowing tiles are treated as barring: a slight hindrance costs less than the detour.
    [Fact]
    public void Slight_hindrance_is_walked_through() => Assert.Equal(3, MudCrossed(0.1f, MudPatch));

    // Breaks if a slowing tile cannot be crossed when there is no other way.
    [Fact]
    public void Slow_tiles_are_crossed_when_there_is_no_way_round() => Assert.Equal(1, MudCrossed(0.9f, "..u..", "..u..", "..u.."));
}
