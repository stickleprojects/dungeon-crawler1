using System;
using System.Collections.Generic;
using Game.Client.Audio;
using Game.Client.Rendering.Overlay;

namespace Game.Client.Menu;

/// <summary>What on the options screen can be pressed.</summary>
public enum OptionsControl { MusicDown, MusicUp, MusicMute, EffectsDown, EffectsUp, EffectsMute, Back }

/// <summary>One channel's line on the screen: where its name and its level bar go, and its three buttons.</summary>
public readonly record struct ChannelRow(PxRect Name, PxRect Down, PxRect Level, PxRect Up, PxRect Mute);

/// <summary>The controls that work one channel.</summary>
public readonly record struct ChannelControls(OptionsControl Down, OptionsControl Up, OptionsControl Mute);

/// <summary>
/// The options screen at physical resolution, centred in what the safe insets leave. Pure maths: sizes are in dp times the density,
/// and all of it is made smaller together when the screen is too small for it.
/// </summary>
public sealed class OptionsLayout
{
    const float ControlDp = 48f, GapDp = 8f, NameDp = 72f, LevelDp = 120f, MuteDp = 72f, BackDp = 144f;
    const int RowCount = 4; // the title, two channels and Back
    const float WidthDp = NameDp + ControlDp + LevelDp + ControlDp + MuteDp + 4 * GapDp;
    const float HeightDp = RowCount * ControlDp + (RowCount - 1) * GapDp;

    readonly Dictionary<OptionsControl, PxRect> _controls = new();

    /// <summary>The density used, after shrinking to fit.</summary>
    public float Density { get; }
    public PxRect Title { get; }
    public ChannelRow Music { get; }
    public ChannelRow Effects { get; }
    public PxRect Back { get; }

    public OptionsLayout(int width, int height, float density, int safeLeft, int safeTop, int safeRight, int safeBottom)
    {
        int freeWidth = width - safeLeft - safeRight, freeHeight = height - safeTop - safeBottom;
        Density = MathF.Min(density, MathF.Min(freeWidth / (WidthDp + 2 * GapDp), freeHeight / (HeightDp + 2 * GapDp)));
        int left = safeLeft + (freeWidth - Px(WidthDp)) / 2;
        int top = safeTop + (freeHeight - Px(HeightDp)) / 2;
        int rowStep = Px(ControlDp + GapDp);

        Title = new PxRect(left, top, Px(WidthDp), Px(ControlDp));
        Music = Row(left, top + rowStep);
        Effects = Row(left, top + 2 * rowStep);
        Back = new PxRect(left + (Px(WidthDp) - Px(BackDp)) / 2, top + 3 * rowStep, Px(BackDp), Px(ControlDp));

        _controls[OptionsControl.MusicDown] = Music.Down;
        _controls[OptionsControl.MusicUp] = Music.Up;
        _controls[OptionsControl.MusicMute] = Music.Mute;
        _controls[OptionsControl.EffectsDown] = Effects.Down;
        _controls[OptionsControl.EffectsUp] = Effects.Up;
        _controls[OptionsControl.EffectsMute] = Effects.Mute;
        _controls[OptionsControl.Back] = Back;
    }

    public ChannelRow RowOf(SoundChannel channel) => channel switch
    {
        SoundChannel.Music => Music,
        SoundChannel.Effects => Effects,
        _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, AudioSettings.UnknownChannel),
    };

    public static ChannelControls ControlsOf(SoundChannel channel) => channel switch
    {
        SoundChannel.Music => new ChannelControls(OptionsControl.MusicDown, OptionsControl.MusicUp, OptionsControl.MusicMute),
        SoundChannel.Effects => new ChannelControls(OptionsControl.EffectsDown, OptionsControl.EffectsUp, OptionsControl.EffectsMute),
        _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, AudioSettings.UnknownChannel),
    };

    public PxRect RectOf(OptionsControl control) => _controls[control];

    public OptionsControl? At(int x, int y)
    {
        foreach (var (control, bounds) in _controls)
        {
            if (bounds.Contains(x, y)) return control;
        }
        return null;
    }

    int Px(float dp) => (int)MathF.Round(dp * Density);

    ChannelRow Row(int left, int top)
    {
        int height = Px(ControlDp), gap = Px(GapDp);
        var name = new PxRect(left, top, Px(NameDp), height);
        var down = new PxRect(name.Right + gap, top, Px(ControlDp), height);
        var level = new PxRect(down.Right + gap, top, Px(LevelDp), height);
        var up = new PxRect(level.Right + gap, top, Px(ControlDp), height);
        var mute = new PxRect(up.Right + gap, top, Px(MuteDp), height);
        return new ChannelRow(name, down, level, up, mute);
    }
}
