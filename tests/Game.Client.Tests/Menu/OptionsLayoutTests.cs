using System;
using System.Linq;
using Game.Client.Audio;
using Game.Client.Menu;
using Game.Client.Rendering.Overlay;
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

    static OptionsLayout AnyLayout() => new(1024, 704, 1f, 0, 0, 0, 0);

    // Breaks if a channel is given the other channel's row or buttons.
    [Fact]
    public void Each_channel_has_its_own_row_and_buttons()
    {
        var layout = AnyLayout();

        Assert.Equal(layout.Music, layout.RowOf(SoundChannel.Music));
        Assert.Equal(layout.Effects, layout.RowOf(SoundChannel.Effects));
        Assert.Equal(new ChannelControls(OptionsControl.MusicDown, OptionsControl.MusicUp, OptionsControl.MusicMute), OptionsLayout.ControlsOf(SoundChannel.Music));
        Assert.Equal(new ChannelControls(OptionsControl.EffectsDown, OptionsControl.EffectsUp, OptionsControl.EffectsMute), OptionsLayout.ControlsOf(SoundChannel.Effects));
    }

    // Breaks if a channel added later is shown as the effects row, or works the effects buttons.
    [Fact]
    public void An_unknown_channel_is_rejected()
    {
        const SoundChannel unknown = (SoundChannel)99;

        Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => AnyLayout().RowOf(unknown)).ActualValue);
        Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => OptionsLayout.ControlsOf(unknown)).ActualValue);
    }

    [Fact]
    public void A_phones_controls_are_big_enough_to_tap()
    {
        const float density = 3f;
        var layout = new OptionsLayout(2340, 1080, density, 0, 0, 0, 0);
        Assert.All(_controls, control => Assert.True(layout.RectOf(control).H >= HudLayout.MinHitDp * density, control.ToString()));
    }
}
