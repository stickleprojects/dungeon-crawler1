using System.Linq;
using Game.Client.Rendering.Lighting;
using Game.Client.Rendering.Scene;
using Game.Core.Maps;
using Game.Client.Tests.Support;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Rendering.Lighting;

public class WallHeightTexelsTests
{
    const int MaxAnySide = 9;
    // Units. Storing a height in one byte moves it by at most half a step; the rest is room for float rounding.
    const float StoredHeightError = SceneMetrics.MaxWallHeightUnits / byte.MaxValue * 0.51f;

    readonly AnyInput _any;

    public WallHeightTexelsTests(ITestOutputHelper output) => _any = new AnyInput(output);

    /// <summary>What the light shader reads back from a texel.</summary>
    static float HeightIn(Color texel) => texel.R / (float)byte.MaxValue * SceneMetrics.MaxWallHeightUnits;

    // Breaks if x and z are swapped, a row is skipped, or the scale stops matching the shader's: shadows then fall from the wrong tiles.
    [Fact]
    public void Each_tile_height_is_in_the_texel_of_its_column_and_row()
    {
        int width = _any.AnyCount(MaxAnySide);
        int depth = _any.AnyCount(MaxAnySide);
        var heights = Enumerable.Range(0, width * depth).Select(_ => (float)_any.AnyFraction() * SceneMetrics.MaxWallHeightUnits).ToArray();
        var map = new TileMap(width, depth, heights);

        var texels = WallHeightTexels.Of(map);

        Assert.Equal(width * depth, texels.Length);
        for (int z = 0; z < depth; z++)
        {
            for (int x = 0; x < width; x++)
            {
                Assert.InRange(HeightIn(texels[z * width + x]) - map.HeightAt(x, z), -StoredHeightError, StoredHeightError);
            }
        }
    }

    // Breaks if a wall too tall to store wraps round to a low one and lets the light over it.
    [Fact]
    public void A_wall_above_the_largest_stored_height_is_stored_as_that_height()
    {
        float tooTall = SceneMetrics.MaxWallHeightUnits + _any.AnyCount(MaxAnySide);

        var texel = WallHeightTexels.Of(new TileMap(1, 1, new[] { tooTall })).Single();

        Assert.Equal(SceneMetrics.MaxWallHeightUnits, HeightIn(texel));
    }
}
