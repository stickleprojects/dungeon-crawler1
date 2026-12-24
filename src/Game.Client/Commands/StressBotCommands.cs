using Game.Client.Diagnostics;
using Game.Client.Input;
using Game.Client.Rendering;

namespace Game.Client.Commands;

/// <summary>Stress mode: the bot drives the hero and the pointer is ignored. The HUD and its events are the player's.</summary>
internal sealed class StressBotCommands(PlayController play, WorldSession session, Hud hud, OverlayPainter overlays) : PlayerCommands(play, session, hud, overlays)
{
    readonly StressBot _bot = new();

    public override void Submit()
    {
        foreach (var command in _bot.Next(Session.World)) Session.World.Submit(command);
    }

    public override void PollPointer() { }
}
