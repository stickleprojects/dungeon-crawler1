using System.Collections.Generic;
using Game.Core.Items;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Items;

public class DropSpotTests
{
    const float Clear = 0.6f;

    static Vec3 Centre(int x, int z) => new(x + TileMap.TileCentre, 0f, z + TileMap.TileCentre);

    static Vec3 Spot(string[] rows, (int X, int Z) chest, (int X, int Z) hero, params (int X, int Z)[] taken)
    {
        var held = new HashSet<(int, int)>(taken);
        return DropSpot.For(TileMap.FromRows(rows), Centre(chest.X, chest.Z), Centre(hero.X, hero.Z), Clear, (x, z) => held.Contains((x, z)));
    }

    static readonly string[] _room = TestWorlds.OpenRoom(7, 7);

    // Breaks if it no longer lands next to the chest, on the side towards the viewer.
    [Fact]
    public void In_the_open_it_lands_in_front_of_the_chest() => Assert.Equal(Centre(3, 4), Spot(_room, (3, 3), (1, 3)));

    // Breaks if it lands under the hero's feet: it would be drunk without him walking anywhere.
    [Fact]
    public void It_does_not_land_where_the_hero_stands() => Assert.Equal(Centre(4, 3), Spot(_room, (3, 3), (3, 4)));

    // Breaks if two items, or an item and a chest, can share a tile.
    [Fact]
    public void It_does_not_land_on_a_tile_that_holds_something() => Assert.Equal(Centre(4, 3), Spot(_room, (3, 3), (1, 3), (3, 4)));

    // Breaks if it lands on lava, a pit or water, or in a wall, where the hero cannot fetch it.
    [Theory]
    [InlineData('#')]
    [InlineData('~')]
    [InlineData(':')]
    [InlineData('w')]
    public void It_does_not_land_where_the_hero_cannot_stand(char tile)
    {
        var hindrances = new Hindrances(Fire: 1, Chasm: 1, Water: 1, Mud: 0);
        string[] rows = { ".....", ".....", $".{tile}{tile}{tile}.", "....." };
        var ground = TileMap.FromRows(rows).For(hindrances);

        var spot = DropSpot.For(ground, Centre(2, 1), Centre(0, 1), Clear, (_, _) => false);

        Assert.True(ground.IsFloor(spot.TileX, spot.TileZ));
    }

    // Breaks if a floor tile the hero has no way to is chosen: the potion could be seen and never had.
    [Fact]
    public void It_does_not_land_where_there_is_no_way_to()
    {
        string[] rows =
        {
            ".....",
            "..###",
            "..#..",
            "..###",
        };
        // In front of the chest at (2, 0) and right of it are open; the pocket at (3, 2) is shut in.
        var spot = Spot(rows, (3, 0), (0, 0));

        Assert.NotEqual(Centre(3, 2), spot);
        Assert.Equal(Centre(4, 0), spot);
    }

    // Breaks if it is put where a wall is drawn over it while a tile in the open is free.
    [Fact]
    public void It_prefers_a_tile_no_wall_is_drawn_over()
    {
        string[] rows =
        {
            ".......",
            ".......",
            ".......",
            ".......",
            "...#...",
            "...#...",
        };
        // A wall is in front of (3, 3), the first choice beside (3, 2).
        Assert.Equal(Centre(4, 2), Spot(rows, (3, 2), (0, 0)));
    }

    // Breaks if a chest with nothing free beside it gives nothing, or puts it in a wall.
    [Fact]
    public void Shut_in_it_lands_on_the_chests_own_tile() => Assert.Equal(Centre(1, 1), Spot(new[] { "###..", "#.#..", "#.#..", "#...." }, (1, 1), (3, 3), (1, 2), (0, 2), (2, 2)));

    // Breaks if there is no last resort when even the chest's tile will not do.
    [Fact]
    public void With_no_tile_at_all_it_lands_at_the_heros_feet() => Assert.Equal(Centre(0, 0), Spot(new[] { "..", ".." }, (0, 0), (0, 0), (1, 0), (0, 1), (1, 1)));
}
