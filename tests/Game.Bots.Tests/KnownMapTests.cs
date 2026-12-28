using Game.Core.Maps;
using Xunit;

namespace Game.Bots.Tests;

public class KnownMapTests
{
    // Breaks if the bot can plan through land it has never had on screen.
    [Fact]
    public void Land_never_on_screen_is_unknown_and_not_floor()
    {
        var map = Arena.Open(60, 60);
        var known = new KnownMap(map.Width, map.Depth);

        known.Look(map, map, Arena.At(5, 5));

        Assert.True(known.Ground.IsFloor(8, 5));
        Assert.False(known.IsSeen(55, 55));
        Assert.False(known.Ground.IsFloor(55, 55));
    }

    // Breaks if it forgets what it saw once the screen has moved on.
    [Fact]
    public void What_was_seen_is_remembered()
    {
        var map = Arena.Open(60, 60);
        var known = new KnownMap(map.Width, map.Depth);

        known.Look(map, map, Arena.At(5, 5));
        known.Look(map, map, Arena.At(55, 55));

        Assert.True(known.Ground.IsFloor(8, 5));
    }

    // Breaks if a wall it has seen is taken for floor.
    [Fact]
    public void A_seen_wall_keeps_its_height()
    {
        var map = TileMap.FromRows("..m..");
        var known = new KnownMap(map.Width, map.Depth);

        known.Look(map, map, Arena.At(0, 0));

        Assert.Equal(1f, known.Walls.HeightAt(2, 0));
    }
}
