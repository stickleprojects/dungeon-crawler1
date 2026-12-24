using Game.Client.Rendering;
using Xunit;

namespace Game.Client.Tests;

public class MaskStripTests
{
    static readonly PixelMask[] Masks = { PixelMask.Solid(2, 3), PixelMask.Solid(4, 1), PixelMask.Solid(1, 5) };

    readonly MaskStrip _strip = new(Masks);

    [Fact]
    public void Each_region_has_the_size_of_its_picture()
    {
        for (int i = 0; i < Masks.Length; i++) Assert.Equal((Masks[i].Width, Masks[i].Height), (_strip.Region(i).W, _strip.Region(i).H));
    }

    [Fact]
    public void Regions_are_inside_the_strip_and_a_gap_apart()
    {
        for (int i = 0; i < Masks.Length; i++)
        {
            var region = _strip.Region(i);
            Assert.True(region.Right <= _strip.Width && region.Bottom <= _strip.Height);
            if (i > 0) Assert.Equal(_strip.Region(i - 1).Right + MaskStrip.GapPx, region.X);
        }
    }

    [Fact]
    public void Pixels_are_lit_inside_the_regions_and_nowhere_else()
    {
        var pixels = _strip.Pixels();
        for (int y = 0; y < _strip.Height; y++)
        {
            for (int x = 0; x < _strip.Width; x++)
            {
                bool inARegion = false;
                for (int i = 0; i < Masks.Length; i++) inARegion |= _strip.Region(i).Contains(x, y);
                Assert.Equal(inARegion, pixels[y * _strip.Width + x]);
            }
        }
    }
}
