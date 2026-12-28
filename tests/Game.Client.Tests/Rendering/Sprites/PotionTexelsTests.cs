using System.Linq;
using Game.Client.Rendering.Sprites;
using Xunit;

namespace Game.Client.Tests.Rendering.Sprites;

public sealed class PotionTexelsTests
{
    // Breaks if a row is shorter than the others, or a letter has no colour: the textures could not be filled.
    [Fact]
    public void Each_picture_fills_the_frame_in_the_same_shape()
    {
        var colour = PotionTexels.Colour();

        Assert.Equal(PotionTexels.Width * PotionTexels.Height, colour.Length);
        Assert.Equal(colour.Select(texel => texel.A), PotionTexels.Normal().Select(texel => texel.A));
        Assert.Equal(colour.Select(texel => texel.A), PotionTexels.Heights().Select(texel => texel.A));
    }

    // Breaks if the flask floats or sinks: its anchor must be a drawn pixel on the bottom row.
    [Fact]
    public void It_stands_on_its_anchor()
    {
        Assert.Equal(PotionTexels.Height - 1, PotionTexels.AnchorY);
        Assert.NotEqual(0, PotionTexels.Colour()[PotionTexels.AnchorY * PotionTexels.Width + PotionTexels.AnchorX].A);
    }

    // Breaks if the heights are upside down, which would throw its shadowing off.
    [Fact]
    public void It_is_higher_at_the_top_than_at_the_bottom()
    {
        var heights = PotionTexels.Heights();
        int Middle(int row) => heights[row * PotionTexels.Width + PotionTexels.AnchorX].R;

        Assert.True(Middle(0) > Middle(PotionTexels.Height - 1));
    }
}
