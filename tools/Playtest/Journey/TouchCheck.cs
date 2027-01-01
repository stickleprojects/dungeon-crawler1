using System.Collections.Generic;
using System.Linq;
using Game.Client.Runs;
using Game.Core;

namespace Playtest.Journey;

/// <summary>Whether what a finger's gesture made the game do is the command that was meant.</summary>
public static class TouchCheck
{
    /// <summary>A screen pixel is about a twentieth of a unit; farther off than this the tap went somewhere else.</summary>
    const float MaxMatchDistanceWorldUnits = 0.5f;

    /// <returns>Null when they agree, else how they differ.</returns>
    public static string? Difference(Command meant, IReadOnlyList<PointerOutcome> got)
    {
        if (got.Count == 0) return $"meant {meant}: the game got no command";
        if (got.Count > 1 || !IsSameCommand(meant, got[0].Command)) return $"meant {meant}: the game got {string.Join(", ", got.Select(outcome => outcome.Command))}";
        return got[0].Result.Accepted ? null : $"meant {meant}: the game refused it, {got[0].Result.Reason}";
    }

    static bool IsSameCommand(Command meant, Command got) => (meant, got) switch
    {
        (MoveTo a, MoveTo b) => a.Target.GroundDistanceTo(b.Target) <= MaxMatchDistanceWorldUnits,
        (Attack { TargetPoint: Vec3 a }, Attack { TargetPoint: Vec3 b }) => a.GroundDistanceTo(b) <= MaxMatchDistanceWorldUnits,
        _ => meant.Equals(got),
    };
}
