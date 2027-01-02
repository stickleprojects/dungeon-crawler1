using System.Linq;
using Game.Client.Menu;
using Game.Screenplay;

namespace Playtest.Journey;

/// <summary>Taps one button of the start screen; a button that is not shown fails the step.</summary>
public sealed class TapStartButton(StartScreenButton button) : ITask
{
    public void PerformAs(Actor actor)
    {
        var shown = actor.Using<DesktopGame>().View.VisibleStartButtons.Where(candidate => candidate.Button == button).ToList();
        JourneyRun.Require(shown.Count == 1, $"no {button} on the start screen");
        actor.AttemptsTo(new TapPixel(shown[0].X, shown[0].Y));
    }
}
