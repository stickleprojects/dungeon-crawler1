using Game.Client.Diagnostics.Stress;
using Game.Client.Input;
using Game.Client.Rendering.Overlay;

namespace Game.Client.Commands;

/// <summary>Stress mode: the bot drives the hero and the pointer is ignored. The HUD and its events are the player's.</summary>
internal sealed class StressBotCommands(PlayController play, WorldSession session, Hud hud, OverlayPainter overlays, StressBot bot) : PlayerCommands(play, session, hud, overlays)
{

    public override void Submit()
    {
        foreach (var command in bot.Next(Session.World)) Session.World.Submit(command);
    }

    public override void PollPointer() { }

    public override void PressTorchKey() { }
}
