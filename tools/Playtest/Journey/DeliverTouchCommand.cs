using System.Collections.Generic;
using Game.Client.Runs;
using Game.Core;
using Game.Screenplay;

namespace Playtest.Journey;

/// <summary>One finger gives the game a command, by a tap or a held press; the step fails unless the game got and took exactly that.</summary>
public sealed class DeliverTouchCommand(Command command) : ITask
{
    public void PerformAs(Actor actor)
    {
        var game = actor.Using<DesktopGame>();
        var finger = new FingerDriver(game);
        finger.Submit(command);
        var got = new List<PointerOutcome>();
        while (finger.IsGesturing)
        {
            game.StepFrame(finger.TakePointerEvent());
            got.AddRange(game.View.PointerOutcomes);
        }
        string? difference = TouchCheck.Difference(command, got);
        JourneyRun.Require(difference == null, difference ?? "");
    }
}
