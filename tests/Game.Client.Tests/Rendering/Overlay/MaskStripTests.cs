using Game.Client.Rendering.Overlay;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

public class MaskStripTests
{
    static readonly PixelMask[] _masks = { PixelMask.Solid(2, 3), Uneven(), PixelMask.Solid(1, 5) };

    static PixelMask Uneven() => PixelMask.FromRows("uneven", new[] { "#..#", ".#.." }, '#', '.');

    readonly MaskStrip _strip = new(_masks);

    [Fact]
    public void Each_region_has_the_size_of_its_picture()
    {
        for (int i = 0; i < _masks.Length; i++) Assert.Equal((_masks[i].Width, _masks[i].Height), (_strip.Region(i).W, _strip.Region(i).H));
    }

    [Fact]
    public void Regions_are_inside_the_strip()
    {
        for (int i = 0; i < _masks.Length; i++) Assert.True(_strip.Region(i).Right <= _strip.Width && _strip.Region(i).Bottom <= _strip.Height);
    }

    [Fact]
    public void Regions_are_a_gap_apart()
    {
        for (int i = 1; i < _masks.Length; i++) Assert.Equal(_strip.Region(i - 1).Right + MaskStrip.GapPx, _strip.Region(i).X);
    }

    [Fact]
    public void Each_region_holds_its_picture_and_nothing_else_is_lit()
    {
        var pixels = _strip.Pixels();
        for (int y = 0; y < _strip.Height; y++)
        {
            for (int x = 0; x < _strip.Width; x++)
            {
                bool expected = false;
                for (int i = 0; i < _masks.Length; i++)
                {
                    var region = _strip.Region(i);
                    if (region.Contains(x, y)) expected = _masks[i][x - region.X, y - region.Y];
                }
                Assert.Equal(expected, pixels[y * _strip.Width + x]);
            }
        }
    }
}
