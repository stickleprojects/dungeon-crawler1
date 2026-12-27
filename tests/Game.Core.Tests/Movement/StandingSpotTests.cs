using Game.Core.Maps;
using Game.Core.Movement;
using Xunit;

namespace Game.Core.Tests.Movement;

/// <summary>Where to walk to when the target is somewhere the walker cannot go.</summary>
public class StandingSpotTests
{
    static Vec3 Centre(int x, int z) => new(x + 0.5f, 0f, z + 0.5f);

    static Vec3? Toward(TileMap map, Vec3 from, Vec3 target, float range) => StandingSpot.Toward(map, map.For(new Hindrances(Fire: 1f, Chasm: 1f)), from, target, range);

    // Breaks if a target he can walk to is swapped for a tile beside it.
    [Fact]
    public void A_walkable_target_is_the_spot()
    {
        var target = new Vec3(2.2f, 0f, 0.7f);
        Assert.Equal(target, Toward(TileMap.FromRows("...."), Centre(0, 0), target, 1f));
    }

    // Breaks if the spot is not the walkable tile nearest the target on a side he can get to.
    [Fact]
    public void A_target_across_a_gap_gives_the_nearest_tile_he_can_reach()
    {
        var map = TileMap.FromRows("..~..");
        Assert.Equal(Centre(1, 0), Toward(map, Centre(0, 0), Centre(2, 0), 2f));
    }

    // Breaks if a spot with no path to it is chosen.
    [Fact]
    public void A_spot_he_cannot_reach_is_passed_over()
    {
        var map = TileMap.FromRows("..~:.");
        Assert.Equal(Centre(1, 0), Toward(map, Centre(0, 0), Centre(3, 0), 2f));
    }

    // Breaks if a floor tile he cannot get to is still chosen, though the target is in range from this side.
    [Fact]
    public void A_target_cut_off_beyond_a_gap_gives_a_spot_on_this_side() =>
        Assert.Equal(Centre(1, 0), Toward(TileMap.FromRows("..~."), Centre(0, 0), Centre(3, 0), 2f));

    // Breaks if he is sent behind a wall to strike through it.
    [Fact]
    public void A_wall_between_the_spot_and_the_target_rules_the_spot_out() =>
        Assert.Null(Toward(TileMap.FromRows("..#~"), Centre(0, 0), Centre(3, 0), 2f));

    // Breaks if a target out of reach from anywhere still gives a spot.
    [Fact]
    public void Nothing_in_range_gives_no_spot() => Assert.Null(Toward(TileMap.FromRows(".~~~"), Centre(0, 0), Centre(3, 0), 1.3f));
}
