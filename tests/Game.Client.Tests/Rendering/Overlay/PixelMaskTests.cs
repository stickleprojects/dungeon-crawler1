using System;
using Game.Client.Rendering.Overlay;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

public class PixelMaskTests
{
    const char Lit = '#';
    const string Name = "probe";

    static PixelMask Read(params string[] rows) => PixelMask.FromRows(Name, rows, Lit, '.', 'o');

    static string WrongProperty(Action read) => Assert.Throws<InputFormatException>(read).Property;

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

    [Fact]
    public void A_picture_with_no_rows_is_rejected() => Assert.Equal($"{Name}.rows", WrongProperty(() => Read()));

    [Fact]
    public void A_picture_with_no_columns_is_rejected() => Assert.Equal($"{Name}.rows", WrongProperty(() => Read("")));

    [Fact]
    public void A_row_of_another_width_is_rejected_by_its_number() => Assert.Equal($"{Name}.rows[1]", WrongProperty(() => Read("##", "#")));

    [Fact]
    public void An_unknown_character_is_rejected_by_its_cell() => Assert.Equal($"{Name}.rows[1][1]", WrongProperty(() => Read("##", "#x")));

    [Theory]
    [InlineData(3, 1)]
    [InlineData(2, 2)]
    public void A_picture_of_the_wrong_size_is_rejected_by_name(int width, int height) =>
        Assert.Equal(Name, WrongProperty(() => Read("##").RequireSize(Name, width, height)));

    [Fact]
    public void A_column_past_the_edge_is_rejected()
    {
        var mask = PixelMask.Solid(2, 2);
        Assert.Equal("x", Assert.Throws<ArgumentOutOfRangeException>(() => mask[mask.Width, 0]).ParamName);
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
