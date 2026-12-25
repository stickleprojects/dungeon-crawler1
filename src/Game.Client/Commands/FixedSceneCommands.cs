namespace Game.Client.Commands;

/// <summary>Plays the <see cref="FixedScene"/> command list: no pointer and no HUD.</summary>
internal sealed class FixedSceneCommands(WorldSession session) : CommandSource
{
    public override void Submit()
    {
        foreach (var command in FixedScene.CommandsAt(session.World.TickCount, session.World)) session.World.Submit(command);
    }
}
