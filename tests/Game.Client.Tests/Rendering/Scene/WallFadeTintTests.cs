using System;
using Game.Client.Rendering.Scene;
using Game.Client.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Rendering.Scene;

public class WallFadeTintTests
{
    readonly AnyInput _any;

    public WallFadeTintTests(ITestOutputHelper output) => _any = new AnyInput(output);

    // Breaks if two corners that need different dithers get one code, so that walls drop different screen pixels and add up.
    [Fact]
    public void Each_corner_parity_has_its_own_code()
    {
        int height = _any.AnyCount(WallFadeTint.MaxTextureHeight);

        var codes = new[] { WallFadeTint.Of(0, 0, height), WallFadeTint.Of(1, 0, height), WallFadeTint.Of(0, 1, height), WallFadeTint.Of(1, 1, height) };

        Assert.Equal(4, new System.Collections.Generic.HashSet<byte>(codes).Count);
        Assert.Equal(codes[3], WallFadeTint.Of(-1, -1, height));
    }

    // Breaks if a code means "drawn whole" to the shader, which reads 0 and 255 so.
    [Theory]
    [InlineData(1)]
    [InlineData(WallFadeTint.MaxTextureHeight)]
    public void A_code_is_never_one_that_means_whole(int height)
    {
        Assert.InRange(WallFadeTint.Of(0, 0, height), 1, 254);
        Assert.InRange(WallFadeTint.Of(1, 1, height), 1, 254);
    }

    // Breaks if a wall too tall for the code wraps round into another height without a word.
    [Theory]
    [InlineData(0)]
    [InlineData(WallFadeTint.MaxTextureHeight + 1)]
    public void A_height_the_code_cannot_carry_is_named(int height)
    {
        var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => WallFadeTint.Of(0, 0, height));

        Assert.Equal("textureHeight", thrown.ParamName);
        Assert.Equal(height, thrown.ActualValue);
    }
}
