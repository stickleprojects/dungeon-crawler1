using System;
using Game.Client.Audio;
using Game.Client.Input;
using Game.Client.Launch;
using Game.Client.Rendering.Overlay;

namespace Game.Client.Menu;

/// <summary>
/// The options screen of a game in play: whether it is open, and what a finger on it does. It is opened by the HUD's options button and
/// closed by Back. While it is open it takes every pointer event, and the game is paused. No MonoGame, so it is unit-tested.
/// </summary>
public sealed class OptionsMenu
{
    readonly AudioControls _audio;
    readonly Func<(int Width, int Height)> _viewSize;
    readonly float _density;
    readonly SafeArea _safeArea; // read at each use: Android changes it while the game runs
    OptionsControl? _pressed;

    public OptionsMenu(AudioControls audio, Func<(int Width, int Height)> viewSize, float density, SafeArea safeArea)
    {
        _audio = audio;
        _viewSize = viewSize;
        _density = density;
        _safeArea = safeArea;
    }

    public bool IsOpen { get; private set; }

    public AudioSettings Settings => _audio.Settings;

    /// <summary>The control a finger is down on.</summary>
    public OptionsControl? Pressed => _pressed;

    public OptionsLayout Layout(int width, int height) =>
        new(width, height, _density, _safeArea.Left, _safeArea.Top, _safeArea.Right, _safeArea.Bottom);

    /// <summary>The pixel is on the HUD button that opens the screen.</summary>
    public bool IsOnButton(int x, int y)
    {
        var (_, height) = _viewSize();
        return HudLayout.OptionsButtonRect(height, _density, _safeArea.Left, _safeArea.Bottom).Contains(x, y);
    }

    public void Open()
    {
        IsOpen = true;
        _pressed = null;
    }

    public void Close()
    {
        IsOpen = false;
        _pressed = null;
    }

    public void ToggleMuteAll() => _audio.ToggleMuteAll();

    /// <summary>A pointer event while open. A control acts when the finger goes down and comes up on it, so a finger can slide off to think again.</summary>
    public void Pointer(PointerPhase phase, int x, int y)
    {
        var (width, height) = _viewSize();
        switch (phase)
        {
            case PointerPhase.Down:
                _pressed = Layout(width, height).At(x, y);
                break;
            case PointerPhase.Up:
                var released = Layout(width, height).At(x, y);
                if (_pressed != null && released == _pressed) Act(_pressed.Value);
                _pressed = null;
                break;
            case PointerPhase.Cancel:
                _pressed = null;
                break;
            case PointerPhase.Move:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(phase), phase, "unknown pointer phase");
        }
    }

    void Act(OptionsControl control)
    {
        switch (control)
        {
            case OptionsControl.MusicDown: _audio.Step(SoundChannel.Music, -1); break;
            case OptionsControl.MusicUp: _audio.Step(SoundChannel.Music, 1); break;
            case OptionsControl.MusicMute: _audio.ToggleMute(SoundChannel.Music); break;
            case OptionsControl.EffectsDown: _audio.Step(SoundChannel.Effects, -1); break;
            case OptionsControl.EffectsUp: _audio.Step(SoundChannel.Effects, 1); break;
            case OptionsControl.EffectsMute: _audio.ToggleMute(SoundChannel.Effects); break;
            case OptionsControl.Back: Close(); break;
            default: throw new ArgumentOutOfRangeException(nameof(control), control, "no action for this control");
        }
    }
}
