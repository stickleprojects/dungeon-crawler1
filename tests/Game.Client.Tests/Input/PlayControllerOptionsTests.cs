using System.Collections.Generic;
using System.IO;
using Game.Client.Audio;
using Game.Client.Cameras;
using Game.Client.Input;
using Game.Client.Launch;
using Game.Client.Menu;
using Game.Client.Rendering.Overlay;
using Game.Core;
using Game.Core.Combat;
using Game.Client.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Input;

/// <summary>The pointer of a game that has an options screen: what reaches the screen, and what must not reach the world.</summary>
public class PlayControllerOptionsTests
{
    const int Width = 768, Height = 512;
    const float Density = 1f;
    const int TicksHeld = PlayInput.HoldTicks + 1;

    readonly AudioControls _audio = new(new MemoryAudioSettingsStore());
    readonly OptionsMenu _menu;
    readonly PlayController _play;
    readonly WorldSession _session;
    readonly StringWriter _log = new();

    public PlayControllerOptionsTests()
    {
        var hero = new Vec3(7.5f, 0f, 7.5f);
        var camera = new Camera();
        camera.Configure(14f, Width / 4, Height / 4, 4, 0);
        camera.Place(hero.X, hero.Z, false);
        _session = new WorldSession(() => TestWorlds.OpenRoom(hero, 1), smooth: false, _ => { }, eventLog: null);
        _menu = new OptionsMenu(_audio, () => (Width, Height), Density, new SafeArea());
        _play = new PlayController(_session, camera, () => (Width, Height), Density, () => 0, () => 0f, (_, _) => false, new List<ScriptStep>(), () => { }, _log,
            logPointer: false, logCommands: true, _menu);
    }

    void Tick(int ticks = 1)
    {
        for (int i = 0; i < ticks; i++) _session.Step(_play.Tick);
    }

    void Press(PointerPhase phase, PxRect on) => _play.Press(phase, on.CenterX, on.CenterY);

    void Tap(PxRect on)
    {
        Press(PointerPhase.Down, on);
        Press(PointerPhase.Up, on);
        Tick();
    }

    static PxRect OptionsButton => HudLayout.OptionsButtonRect(Height, Density, 0, 0);

    PxRect Control(OptionsControl control) => _menu.Layout(Width, Height).RectOf(control);

    // Somewhere that is floor and no button: a tap there is an order to move.
    static PxRect Floor => new(Width / 4, Height / 2, 2, 2);

    // Breaks if the button's tap also reaches the world under it.
    [Fact]
    public void A_tap_on_the_options_button_pauses_and_orders_nothing()
    {
        Tap(OptionsButton);
        Assert.True(_play.Paused);
        Assert.Empty(_log.ToString());
    }

    [Fact]
    public void A_tap_while_open_orders_nothing()
    {
        Tap(OptionsButton);
        Tap(Floor);
        Assert.Empty(_log.ToString());
    }

    [Fact]
    public void After_back_a_tap_is_the_worlds_again()
    {
        Tap(OptionsButton);
        Tap(Control(OptionsControl.Back));
        Assert.False(_play.Paused);
        Tap(Floor);
        Assert.Contains(nameof(MoveTo), _log.ToString());
    }

    // Breaks if the fireball being aimed is thrown at the floor under the button, or after the screen is closed.
    [Fact]
    public void An_aim_released_on_the_options_button_throws_nothing()
    {
        Tap(HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), Width, Height, Density, 0));
        Press(PointerPhase.Down, Floor);
        Tick(TicksHeld);
        Press(PointerPhase.Up, OptionsButton);
        Tick();
        Assert.False(_play.Paused);
        Assert.DoesNotContain(nameof(Attack), _log.ToString());
    }

    [Fact]
    public void A_press_in_progress_when_the_key_opens_the_screen_is_dropped()
    {
        Tap(HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), Width, Height, Density, 0));
        Press(PointerPhase.Down, Floor);
        Tick(TicksHeld);
        _play.PressOptionsKey();
        _play.PressOptionsKey();
        Press(PointerPhase.Up, Floor);
        Tick();
        Assert.DoesNotContain(nameof(Attack), _log.ToString());
    }

    [Fact]
    public void Losing_focus_while_open_drops_the_press()
    {
        Tap(OptionsButton);
        Press(PointerPhase.Down, Control(OptionsControl.Back));
        _play.CancelPointer();
        Press(PointerPhase.Up, Control(OptionsControl.Back));
        Assert.True(_play.Paused);
    }

    [Fact]
    public void The_mute_key_mutes_both_channels()
    {
        _play.PressMuteKey();
        Assert.Equal((0f, 0f), (_audio.MusicGain, _audio.EffectsGain));
    }
}
