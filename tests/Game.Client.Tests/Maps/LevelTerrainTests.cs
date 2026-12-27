using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Core.Maps;
using Xunit;

namespace Game.Client.Tests.Maps;

public sealed class LevelTerrainTests
{
    const string Property = "terrain.data[1]";
    static readonly TerrainLook Lava = TerrainStyles.Named("lava", Property);

    // The second tile of the row has a fire blocker.
    static readonly TileMap FireRow = TileMap.FromRows(".~.");

    static StyledTile Styled(string style) => new(1, 0, style, Property);

    static string WrongProperty(TileMap map, params StyledTile[] styled) => Assert.Throws<MapFormatException>(() => new LevelTerrain(map, styled)).Property;

    // Breaks if a tile's style name does not become its look, or lands on another tile.
    [Fact]
    public void A_styled_tile_has_that_look_and_no_other_tile_does()
    {
        var terrain = new LevelTerrain(FireRow, [Styled(Lava.Name)]);
        Assert.Equal(Lava, terrain.LookAt(1, 0));
        Assert.Null(terrain.LookAt(0, 0));
    }

    // Breaks if a misspelt style is drawn as something else or left out.
    [Fact]
    public void An_unknown_style_is_named() => Assert.Equal(Property, WrongProperty(FireRow, Styled("lavva")));

    // Breaks if a tile can look like lava while barring as a chasm does.
    [Fact]
    public void A_style_on_another_blocker_than_its_own_is_named() => Assert.Equal(Property, WrongProperty(TileMap.FromRows(".:."), Styled(Lava.Name)));

    // Breaks if a blocked tile can bar the way while looking like floor.
    [Fact]
    public void A_blocked_tile_without_a_style_is_named() => Assert.Equal(Property, WrongProperty(FireRow));
}
