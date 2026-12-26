using System.Collections.Generic;

namespace Playtest.Gates;

/// <summary>
/// Fails when a living enemy that should be on screen adds nothing to the picture several turns running. A wall that hides an enemy
/// entirely for that long fails it too: the player cannot see it either.
/// </summary>
public sealed class StateVisibleGate : IGate
{
    public const string Name = "stateVisible";
    /// <summary>Changed pixels under which an enemy is not to be seen: four internal pixels at the reference picture's scale of 4.</summary>
    public const int MinPixels = 64;
    /// <summary>Turns running it may be unseen before the run stops: passing behind a wall's corner for a turn is honest.</summary>
    public const int HiddenLimit = 3;

    readonly Dictionary<int, int> _hidden = new();

    public GateFailure? Check(Turn turn)
    {
        GateFailure? failure = null;
        var stillHidden = new Dictionary<int, int>();
        foreach (var sighting in turn.Sightings)
        {
            if (sighting.ChangedPixels >= MinPixels) continue;
            int turns = _hidden.GetValueOrDefault(sighting.Id) + 1;
            stillHidden[sighting.Id] = turns;
            if (turns >= HiddenLimit)
                failure ??= new GateFailure(Name, "something that should be on screen cannot be seen",
                    $"{sighting.Kind} {sighting.Id} at {sighting.ScreenX:F0},{sighting.ScreenY:F0} changed {sighting.ChangedPixels} pixels, {turns} turns running, at tick {turn.After.Tick}");
        }
        _hidden.Clear(); // one that is seen, or no longer expected, starts again
        foreach (var (id, turns) in stillHidden) _hidden[id] = turns;
        return failure;
    }
}
