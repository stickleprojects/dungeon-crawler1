using System;
using Game.Client.Menu;
using Game.Client.Rendering.Overlay;
using Game.Core.Balancing;
using Xunit;

namespace Game.Client.Tests.Menu;

public sealed class StartMenuLayoutTests
{
    // Breaks if the screen is laid out off the edge, or the title over the buttons, on a phone, a desktop window or a tiny one.
    [Theory]
    [InlineData(2340, 1080, 3f)]
    [InlineData(1024, 704, 1f)]
    [InlineData(400, 240, 3f)]
    public void The_title_and_the_buttons_fit_the_screen_without_overlapping(int width, int height, float density)
    {
        var layout = new StartMenuLayout(width, height, density);
        var screen = new PxRect(0, 0, width, height);
        var easy = layout.Button(Difficulty.Easy);
        var medium = layout.Button(Difficulty.Medium);
        var hard = layout.Button(Difficulty.Hard);
        Assert.All(new[] { easy, medium, hard }, button => Assert.Equal(button, PxRect.Intersect(button, screen)));
        Assert.True(easy.Right < medium.X && medium.Right < hard.X);
        Assert.True(layout.TitleTop >= 0);
        Assert.True(layout.TitleTop + PixelFont.H * layout.TitleScale < layout.SubtitleTop);
        Assert.True(layout.SubtitleTop + PixelFont.H * layout.TextScale < easy.Y);
    }

    // Breaks if buttons stop growing with the screen's density and become too small for a finger.
    [Fact]
    public void A_button_is_at_least_a_finger_high_on_a_phone()
    {
        const float density = 3f;
        var button = new StartMenuLayout(2340, 1080, density).Button(Difficulty.Medium);
        Assert.True(button.H >= HudLayout.MinHitDp * density);
    }

    // Breaks if a tap is matched to another button than the one drawn there.
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    public void The_button_at_its_centre_is_itself(Difficulty difficulty)
    {
        var layout = new StartMenuLayout(1024, 704, 1f);
        var button = layout.Button(difficulty);
        Assert.Equal(difficulty, layout.ButtonAt(button.CenterX, button.CenterY));
    }

    [Fact]
    public void There_is_no_button_in_a_corner() => Assert.Null(new StartMenuLayout(1024, 704, 1f).ButtonAt(0, 0));

    [Theory]
    [InlineData(0, 704, 1f, "width")]
    [InlineData(1024, 0, 1f, "height")]
    [InlineData(1024, 704, 0f, "density")]
    public void A_size_that_is_not_positive_is_refused_by_name(int width, int height, float density, string name) =>
        Assert.Equal(name, Assert.Throws<ArgumentOutOfRangeException>(() => new StartMenuLayout(width, height, density)).ParamName);
}
