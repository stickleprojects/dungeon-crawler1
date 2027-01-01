using Game.Client.Input;
using Game.Client.Runs;
using Game.Screenplay;

namespace Playtest.Journey;

/// <summary>Puts a finger down on one screen pixel and lifts it on the next frame.</summary>
public sealed class TapPixel(int x, int y) : ITask
{
    public void PerformAs(Actor actor)
    {
        var game = actor.Using<DesktopGame>();
        game.StepFrame(new HeldPointer(PointerPhase.Down, x, y));
        game.StepFrame(new HeldPointer(PointerPhase.Up, x, y));
    }
}
