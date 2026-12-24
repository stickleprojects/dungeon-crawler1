using System;
using Game.Client.Rendering;
using Xunit;

namespace Game.Client.Tests;

public class PixelMaskTests
{
    const char Lit = '#';
    const string Alphabet = "#.o";
    const string Name = "probe";

    static PixelMask Read(params string[] rows) => PixelMask.FromRows(Name, rows, Lit, Alphabet);

    [Fact]
    public void Only_the_lit_character_lights_a_pixel()
    {
        var mask = Read("#.o",
                        "o.#");
        Assert.Equal((3, 2), (mask.Width, mask.Height));
        for (int y = 0; y < mask.Height; y++)
        {
            for (int x = 0; x < mask.Width; x++) Assert.Equal((x, y) is (0, 0) or (2, 1), mask[x, y]);
        }
    }

    [Theory]
    [InlineData("##", "#")]
    [InlineData("##", "#x")]
    [InlineData("", "")]
    public void A_bad_picture_is_rejected_by_name(string first, string second)
    {
        var thrown = Assert.Throws<ArgumentException>(() => Read(first, second));
        Assert.Contains(Name, thrown.Message);
    }

    [Fact]
    public void A_solid_picture_lights_every_pixel()
    {
        var mask = PixelMask.Solid(2, 3);
        for (int y = 0; y < mask.Height; y++)
        {
            for (int x = 0; x < mask.Width; x++) Assert.True(mask[x, y]);
        }
    }
}
