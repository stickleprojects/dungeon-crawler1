using System;
using System.Linq;
using Game.Client.Menu;
using Game.Client.Rendering;
using Xunit;

namespace Game.Client.Tests.Menu;

public class OptionsLayoutTests
{
    // A phone in landscape, a plain desktop window, and a window too small for the sizes in dp.
    public static TheoryData<int, int, float> Screens => new() { { 2340, 1080, 3f }, { 1024, 704, 1f }, { 320, 180, 3f } };

    static readonly OptionsControl[] _controls = Enum.GetValues<OptionsControl>();

    // Breaks if a control leaves the screen or goes under a cutout.
    [Theory]
    [MemberData(nameof(Screens))]
    public void Every_control_is_inside_the_safe_area(int width, int height, float density)
    {
        const int inset = 20;
        var layout = new OptionsLayout(width, height, density, inset, inset, inset, inset);
        Assert.All(_controls, control =>
        {
            var bounds = layout.RectOf(control);
            Assert.True(bounds.X >= inset && bounds.Y >= inset && bounds.Right <= width - inset && bounds.Bottom <= height - inset, $"{control} at {bounds}");
        });
    }

    [Theory]
    [MemberData(nameof(Screens))]
    public void No_two_controls_overlap(int width, int height, float density)
    {
        var layout = new OptionsLayout(width, height, density, 0, 0, 0, 0);
        Assert.All(_controls, control => Assert.All(_controls.Where(other => other != control),
            other => Assert.False(layout.RectOf(control).Intersects(layout.RectOf(other)), $"{control} and {other}")));
    }

    [Theory]
    [MemberData(nameof(Screens))]
    public void A_controls_middle_finds_it(int width, int height, float density)
    {
        var layout = new OptionsLayout(width, height, density, 0, 0, 0, 0);
        Assert.All(_controls, control => Assert.Equal(control, layout.At(layout.RectOf(control).CenterX, layout.RectOf(control).CenterY)));
    }

    [Fact]
    public void A_phones_controls_are_big_enough_to_tap()
    {
        const float density = 3f;
        var layout = new OptionsLayout(2340, 1080, density, 0, 0, 0, 0);
        Assert.All(_controls, control => Assert.True(layout.RectOf(control).H >= HudLayout.MinHitDp * density, control.ToString()));
    }
}
