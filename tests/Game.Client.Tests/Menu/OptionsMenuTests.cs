using System;
using Game.Client.Audio;
using Game.Client.Input;
using Game.Client.Launch;
using Game.Client.Menu;
using Game.Client.Rendering.Overlay;
using Xunit;

namespace Game.Client.Tests.Menu;

public class OptionsMenuTests
{
    const int Width = 1280, Height = 720;
    const float Density = 1.5f;

    readonly AudioControls _audio = new(new MemoryAudioSettingsStore());
    readonly OptionsMenu _menu;

    public OptionsMenuTests() => _menu = new OptionsMenu(_audio, () => (Width, Height), Density, new SafeArea());

    PxRect Rect(OptionsControl control) => _menu.Layout(Width, Height).RectOf(control);

    void Tap(OptionsControl control)
    {
        var bounds = Rect(control);
        _menu.Pointer(PointerPhase.Down, bounds.CenterX, bounds.CenterY);
        _menu.Pointer(PointerPhase.Up, bounds.CenterX, bounds.CenterY);
    }

    [Theory]
    [InlineData(OptionsControl.MusicDown, SoundChannel.Music, -1)]
    [InlineData(OptionsControl.MusicUp, SoundChannel.Music, 1)]
    [InlineData(OptionsControl.EffectsDown, SoundChannel.Effects, -1)]
    [InlineData(OptionsControl.EffectsUp, SoundChannel.Effects, 1)]
    public void A_volume_button_moves_its_channel_one_step(OptionsControl control, SoundChannel channel, int step)
    {
        int before = _audio.Settings.Of(channel).Level;
        _menu.Open();
        Tap(control);
        Assert.Equal(before + step, _audio.Settings.Of(channel).Level);
    }

    [Theory]
    [InlineData(OptionsControl.MusicMute, SoundChannel.Music)]
    [InlineData(OptionsControl.EffectsMute, SoundChannel.Effects)]
    public void A_mute_button_mutes_its_channel(OptionsControl control, SoundChannel channel)
    {
        _menu.Open();
        Tap(control);
        Assert.True(_audio.Settings.Of(channel).Muted);
    }

    [Fact]
    public void Back_closes_the_screen()
    {
        _menu.Open();
        Tap(OptionsControl.Back);
        Assert.False(_menu.IsOpen);
    }

    // A finger that slides off a control before lifting has changed its mind.
    [Fact]
    public void A_press_that_ends_elsewhere_does_nothing()
    {
        _menu.Open();
        var back = Rect(OptionsControl.Back);
        _menu.Pointer(PointerPhase.Down, back.CenterX, back.CenterY);
        _menu.Pointer(PointerPhase.Up, 0, 0);
        Assert.True(_menu.IsOpen);
    }

    // The finger that opened the screen lifts over whatever is now under it.
    [Fact]
    public void A_lift_with_no_press_on_the_screen_does_nothing()
    {
        _menu.Open();
        var back = Rect(OptionsControl.Back);
        _menu.Pointer(PointerPhase.Up, back.CenterX, back.CenterY);
        Assert.True(_menu.IsOpen);
    }

    [Fact]
    public void A_cancelled_press_does_nothing()
    {
        _menu.Open();
        var back = Rect(OptionsControl.Back);
        _menu.Pointer(PointerPhase.Down, back.CenterX, back.CenterY);
        _menu.Pointer(PointerPhase.Cancel, back.CenterX, back.CenterY);
        _menu.Pointer(PointerPhase.Up, back.CenterX, back.CenterY);
        Assert.True(_menu.IsOpen);
    }

    [Fact]
    public void An_unknown_pointer_phase_throws_and_names_it()
    {
        var unknown = (PointerPhase)Enum.GetValues<PointerPhase>().Length;
        Assert.Equal("phase", Assert.Throws<ArgumentOutOfRangeException>(() => _menu.Pointer(unknown, 0, 0)).ParamName);
    }
}
