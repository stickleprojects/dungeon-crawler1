using System.Collections.Generic;
using System.Collections.Immutable;
using Game.Bots;

namespace BalanceCheck;

/// <summary>One game a bot played.</summary>
/// <param name="RoomTallies">One for each room of the goals file, in its order, and a last one for the doorways.</param>
public sealed record SimulatedGameResult(GameResult Outcome, IReadOnlyList<RoomTally> RoomTallies)
{
    /// <summary>What says why it was won or lost, by section and measure of the diagnostics report.</summary>
    public ImmutableSortedDictionary<(string Section, string Measure), double> Diagnostics { get; init; } =
        ImmutableSortedDictionary<(string, string), double>.Empty;
}
