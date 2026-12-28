using System;
using Game.Client.Rendering.Scene;
using Xunit;

using Game.Client.Launch;

namespace Game.Client.Tests.Rendering.Scene;

public class TargetFitTests
{
    const int InternalHeightPx = RenderOptions.DefaultInternalHeightPx;

    // Breaks if the scale stops being the whole number of internal heights in the window: the picture would be the wrong size.
    [Fact]
    public void Scale_is_the_whole_multiple_of_the_internal_height_and_the_width_fills_the_window()
    {
        const int scale = 4, widthPx = 256;
        var fit = TargetFit.For(widthPx * scale, InternalHeightPx * scale, InternalHeightPx);
        Assert.Equal(new TargetFit(scale, widthPx), fit);
    }

    // Breaks if a short window gives scale 0: a zero divisor, and targets that never match what was made.
    [Fact]
    public void A_window_shorter_than_the_internal_height_has_scale_one()
    {
        const int widthPx = 300;
        var fit = TargetFit.For(widthPx, InternalHeightPx - 1, InternalHeightPx);
        Assert.Equal(new TargetFit(1, widthPx), fit);
    }

    // Breaks if the minimum width is lost: a very narrow window would get an unusable or empty target.
    [Fact]
    public void A_narrow_window_gets_the_minimum_width()
    {
        var fit = TargetFit.For(TargetFit.MinInternalWidthPx - 1, InternalHeightPx, InternalHeightPx);
        Assert.Equal(TargetFit.MinInternalWidthPx, fit.InternalWidth);
    }

    // Breaks if the width is divided by a different scale than the one returned.
    [Fact]
    public void The_minimum_width_applies_after_the_upscale()
    {
        const int scale = 3;
        var fit = TargetFit.For((TargetFit.MinInternalWidthPx - 1) * scale, InternalHeightPx * scale, InternalHeightPx);
        Assert.Equal(new TargetFit(scale, TargetFit.MinInternalWidthPx), fit);
    }

    // Breaks if a bad internal height reaches the division: the error would not name it.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_non_positive_internal_height_is_rejected_by_name(int internalHeightPx)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => TargetFit.For(640, 480, internalHeightPx));
        Assert.Equal("internalHeightPx", error.ParamName);
    }
}
