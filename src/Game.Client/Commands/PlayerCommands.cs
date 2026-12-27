using System.Collections.Generic;
using Game.Core;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Game.Client.Input;
using Game.Client.Menu;
using Game.Client.Rendering;

namespace Game.Client.Commands;

/// <summary>A pointer drives the hero (a finger, the mouse or a play script), through <see cref="PlayController"/>.</summary>
internal class PlayerCommands(PlayController play, WorldSession session, Hud hud, OverlayPainter overlays, OptionsPainter? options = null) : CommandSource
{
    readonly List<PointerState> _touches = new(); // one frame's touches, reused

    protected WorldSession Session => session;

    public override void Submit() => play.Tick();

    public override void OnWorldEvent(WorldEvent worldEvent) => play.OnWorldEvent(worldEvent);

    public override void Restart() => play.ResetAfterRestart();

    public override void SceneBuilt() => play.BuildHitBoxes();

    public override void DrawAim(float fractionalTick) => overlays.DrawPlay(play, fractionalTick);

    public override void DrawHud(int width, int height)
    {
        hud.Draw(width, height, session.World, play.HeroDead, play.ChestBanner);
        options?.Draw(width, height);
    }

    public override bool Paused => play.Paused;

    public override void PressOptionsKey() => play.PressOptionsKey();

    public override void PressMuteKey() => play.PressMuteKey();

    public override void PollPointer()
    {
        _touches.Clear();
        foreach (var touch in TouchPanel.GetState()) _touches.Add(new PointerState(touch.Id, PhaseOf(touch.State), (int)touch.Position.X, (int)touch.Position.Y));
        var mouse = Mouse.GetState();
        play.Poll(_touches, mouse.LeftButton == ButtonState.Pressed, mouse.X, mouse.Y);
    }

    public override void CancelPointer() => play.CancelPointer();

    public override void PressTorchKey() => play.PressTorchKey();

    public override void Press(PointerPhase phase, int x, int y) => play.Press(phase, x, y);

    static PointerPhase PhaseOf(TouchLocationState state) => state switch
    {
        TouchLocationState.Pressed => PointerPhase.Down,
        TouchLocationState.Moved => PointerPhase.Move,
        TouchLocationState.Released => PointerPhase.Up,
        _ => PointerPhase.Cancel, // Invalid: the touch was cancelled
    };
}
