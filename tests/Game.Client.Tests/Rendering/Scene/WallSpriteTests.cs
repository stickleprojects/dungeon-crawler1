using Game.Client.Rendering.Sprites;
using Xunit;

namespace Game.Client.Tests.Rendering.Scene;

public class WallSpriteTests
{
    // Breaks if a wall is drawn with a sprite that is not the nearest height: a tileset may give any height (wall_6 is 6 units),
    // and there are sprites for four only.
    [Theory]
    [InlineData(0.5f, 50)]
    [InlineData(1f, 100)]
    [InlineData(2f, 200)]
    [InlineData(3f, 300)]
    [InlineData(2.6f, 300)]
    [InlineData(6f, 300)]
    public void AWallTakesTheSpriteNearestItsHeight(float heightUnits, int spriteCentiunits)
    {
        Assert.Equal(spriteCentiunits, Sheets.WallSpriteCentiunits(heightUnits));
    }
}
