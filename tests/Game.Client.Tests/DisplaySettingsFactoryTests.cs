using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Rendering;

namespace Game.Client.Tests;

public sealed class DisplaySettingsFactoryTests(ITestOutputHelper output)
{
    const int MaxAnyWindowSidePx = 4000;

    // The sizes a run has always had: the reference images' width, the desktop height and the phone-shaped live width.
    const int ReferenceImageWidthPx = 1024;
    const int DesktopHeightPx = 704;
    const int LiveWidthPx = 1560;

    [Fact]
    public void Screenshot_window_has_the_reference_image_size()
    {
        var display = DisplaySettingsFactory.Create(Options.DefaultInternalHeight, isScreenshot: true, windowOverride: null);
        Assert.Equal(new DisplaySettings(ReferenceImageWidthPx, DesktopHeightPx, Options.DefaultInternalHeight), display);
    }

    [Fact]
    public void Live_window_has_the_phone_shape()
    {
        var display = DisplaySettingsFactory.Create(Options.DefaultInternalHeight, isScreenshot: false, windowOverride: null);
        Assert.Equal(new DisplaySettings(LiveWidthPx, DesktopHeightPx, Options.DefaultInternalHeight), display);
    }

    [Theory]
    [InlineData(Options.MinInternalHeight)]
    [InlineData(264)]
    [InlineData(352)]
    public void Window_height_is_a_whole_multiple_of_the_internal_height(int internalHeight)
    {
        var display = DisplaySettingsFactory.Create(internalHeight, isScreenshot: false, windowOverride: null);
        Assert.Equal(0, display.WindowHeightPx % internalHeight);
    }

    [Fact]
    public void Internal_height_above_the_desktop_height_is_not_scaled_down()
    {
        var display = DisplaySettingsFactory.Create(Options.MaxInternalHeight, isScreenshot: false, windowOverride: null);
        Assert.Equal(Options.MaxInternalHeight, display.WindowHeightPx);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Window_override_replaces_the_chosen_window_size(bool isScreenshot)
    {
        var any = new AnyInput(output);
        var size = new Point(any.AnyCount(MaxAnyWindowSidePx), any.AnyCount(MaxAnyWindowSidePx));
        var display = DisplaySettingsFactory.Create(Options.DefaultInternalHeight, isScreenshot, size);
        Assert.Equal(new DisplaySettings(size.X, size.Y, Options.DefaultInternalHeight), display);
    }
}
