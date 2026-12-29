using System.Collections.Generic;
using System.Collections.Immutable;
using Game.Bots;
using Game.Core.Balancing;
using Xunit;

namespace BalanceCheck.Tests;

public class OutcomeDriversReportTests
{
    // Breaks if won and lost games are mixed, or a figure is not averaged over its column's games.
    [Fact]
    public void Each_figure_is_averaged_over_the_games_of_its_column()
    {
        var swings = ImmutableSortedDictionary<(string, string), double>.Empty;
        IReadOnlyList<SimulatedGameResult> games =
        [
            new(new GameResult(GameEnd.Won, 1, 1), []) { Diagnostics = swings.Add(("attacks", "swings"), 8) },
            new(new GameResult(GameEnd.Died, 1, 0), []) { Diagnostics = swings.Add(("attacks", "swings"), 3) },
            new(new GameResult(GameEnd.TimedOut, 1, 1), []),
        ];

        string report = OutcomeDriversReport.Render(["map=m"], [KeyValuePair.Create((BotKind.Regular, Difficulty.Hard), games)]);

        Assert.Contains("- map=m", report);
        Assert.Contains("| Figure | hard won | hard lost |", report);
        Assert.Contains("| games | 1 | 2 |", report);
        Assert.Contains("| swings | 8 | 1.5 |", report);
    }
}
