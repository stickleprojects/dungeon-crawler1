using System.Collections.Generic;

namespace Playtest.Gates;

/// <summary>Sees only the facts and the picture, and stops the run at the first gate that fails. It never helps the player.</summary>
public sealed class Referee(IReadOnlyList<IGate> gates)
{
    public static Referee Standard(float density) => new([new ScreenAliveGate(), new ClicksLandGate(density), new StateVisibleGate()]);

    public GateFailure? Check(Turn turn)
    {
        // Every gate sees every turn: each keeps count over turns.
        GateFailure? first = null;
        foreach (var gate in gates)
        {
            var failure = gate.Check(turn);
            first ??= failure;
        }
        return first;
    }
}
