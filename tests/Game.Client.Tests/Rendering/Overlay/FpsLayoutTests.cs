using System;
using Game.Client.Rendering.Overlay;
using Game.Client.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Rendering.Overlay;

public class FpsLayoutTests
{
    const string Text = "FPS 60 UPD 1.2 DRAW 3.4"; // any text; its length is what the layout reads
    const int ScreenWidth = 2340; // the S24 in landscape
    const float PhoneDensity = 3f;
    const float DesktopDensity = 1f;
    const int MaxAnyTopInset = 100;

    readonly AnyInput _any;

    public FpsLayoutTests(ITestOutputHelper output) => _any = new AnyInput(output);

    static (PxRect Backdrop, int TextX, int TextY, int Scale) Label(float density = PhoneDensity, int safeTop = 0) =>
        HudLayout.FpsLabel(Text, ScreenWidth, density, safeTop);

    // Breaks if the text's width is counted wrongly, which puts it left or right of the middle.
    [Fact]
    public void The_text_is_centred_on_the_screen()
    {
        var label = Label();
        int rightGap = ScreenWidth - (label.TextX + PixelFont.TextWidth(Text, label.Scale));
        Assert.InRange(rightGap - label.TextX, 0, 1); // whole pixels
    }

    // Breaks if the dark backdrop is wider or narrower than the text and its padding.
    [Fact]
    public void The_backdrop_is_the_text_width_plus_one_text_pixel_each_side()
    {
        var label = Label();
        Assert.Equal((label.TextX - label.Scale, PixelFont.TextWidth(Text, label.Scale) + 2 * label.Scale), (label.Backdrop.X, label.Backdrop.W));
    }

    // Breaks if the text moves up or down, or stops following the top inset (it would sit under a camera cutout).
    [Fact]
    public void The_text_sits_just_below_the_top_inset()
    {
        int safeTop = _any.AnyCount(MaxAnyTopInset);
        Assert.Equal(safeTop + HudLayout.FpsTopPaddingPx, Label(safeTop: safeTop).TextY);
    }

    // Breaks if the backdrop no longer covers the text's height and one text pixel above and below.
    [Fact]
    public void The_backdrop_is_the_text_height_plus_one_text_pixel_above_and_below()
    {
        var label = Label();
        Assert.Equal((label.TextY - label.Scale, (PixelFont.H + 2) * label.Scale), (label.Backdrop.Y, label.Backdrop.H));
    }

    // Breaks if a low-density screen gets text too small to read.
    [Fact]
    public void The_text_scale_is_never_below_the_minimum()
    {
        Assert.Equal(HudLayout.FpsTextMinScale, Label(density: DesktopDensity).Scale);
    }

    // Breaks if the text no longer grows with the screen density.
    [Fact]
    public void The_text_scale_follows_a_high_density()
    {
        Assert.Equal((int)PhoneDensity, Label(density: PhoneDensity).Scale);
    }
}
