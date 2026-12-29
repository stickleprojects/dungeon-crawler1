using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Game.Bots;
using Game.Core.Balancing;

namespace BalanceCheck;

/// <summary>
/// The diagnostics report of a balance check: for each bot, what happened in the games it won and in those it lost, at each
/// difficulty. The same input gives the same text.
/// </summary>
public static class OutcomeDriversReport
{
    public static string Render(IReadOnlyList<string> runFacts,
        IReadOnlyList<KeyValuePair<(BotKind Bot, Difficulty Difficulty), IReadOnlyList<SimulatedGameResult>>> played)
    {
        const string none = "-";
        var text = new StringBuilder();
        void Line(string line) => text.Append(line).Append('\n');
        string Row(IEnumerable<string> cells) => $"| {string.Join(" | ", cells)} |";

        Line("# Balance check diagnostics");
        Line("");
        foreach (var fact in runFacts) Line($"- {fact}");
        Line("");
        Line("Each figure is an average over the games of its column: the games won, or those lost (died or timed out). "
            + "So under a \"death\" heading a place or a killer reads as the share of the lost games. \"-\": nothing of the kind happened, or no game is in the column.");

        foreach (var bot in played.Select(cell => cell.Key.Bot).Distinct())
        {
            var columns = played.Where(cell => cell.Key.Bot == bot)
                .SelectMany(cell => new[] { true, false }.Select(won => (
                    Title: $"{cell.Key.Difficulty.Name()} {(won ? "won" : "lost")}",
                    Games: cell.Value.Where(game => (game.Outcome.End == GameEnd.Won) == won).ToList())))
                .ToList();
            Line("");
            Line($"## {LevelGoals.BotKindWords.First(word => word.Value == bot).Key}");
            Line("");
            Line(Row(columns.Select(column => column.Title).Prepend("Figure")));
            Line(Row(columns.Select(_ => "---").Prepend("---")));
            Line(Row(columns.Select(column => column.Games.Count.ToString(CultureInfo.InvariantCulture)).Prepend("games")));
            var sections = columns.SelectMany(column => column.Games).SelectMany(game => game.Diagnostics.Keys).Distinct()
                .GroupBy(key => key.Section).OrderBy(section => section.Key, StringComparer.Ordinal);
            foreach (var section in sections)
            {
                Line(Row(columns.Select(_ => "").Prepend($"**{section.Key}**")));
                foreach (var key in section.OrderBy(key => key.Measure, StringComparer.Ordinal))
                    Line(Row(columns.Select(column =>
                    {
                        double sum = column.Games.Sum(game => game.Diagnostics.GetValueOrDefault(key));
                        return sum == 0 ? none : (sum / column.Games.Count).ToString("0.##", CultureInfo.InvariantCulture);
                    }).Prepend(key.Measure)));
            }
        }
        return text.ToString();
    }
}
