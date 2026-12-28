using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests.Maps;

public class TileCentreTests
{
    // Breaks if x and z are swapped, or the point is no longer the middle of the tile on the ground: walks would end off centre.
    [Fact]
    public void The_centre_of_a_tile_is_half_a_unit_in_from_its_corner()
    {
        const int x = 3, z = 8; // any two different tiles
        Assert.Equal(new Vec3(x + TileMap.TileCentre, 0f, z + TileMap.TileCentre), TileMap.CentreOf(x, z));
    }
}
