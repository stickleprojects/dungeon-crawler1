using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Game.Bots;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;

namespace BalanceCheck;

/// <summary>The report of a balance check: the targets, the results and where games are lost. The same input gives the same text.</summary>
public static class MarkdownReport
{
    /// <param name="runFacts">What the run was of (map, balance, seeds, commit), a line each.</param>
    /// <param name="played">The games of each bot at each difficulty, in the order to report them.</param>
    public static string RenderRunResults(LevelGoals goals, IReadOnlyList<string> runFacts,
        IReadOnlyList<KeyValuePair<(BotKind Bot, Difficulty Difficulty), IReadOnlyList<SimulatedGameResult>>> played)
    {
        const string none = "-", doorways = "doorways";
        var text = new StringBuilder();
        void Line(FormattableString line) => text.Append(FormattableString.Invariant(line)).Append('\n');
        void Heading(string heading, params string[] columns)
        {
            Line($"");
            Line($"{heading}");
            Line($"");
            if (columns.Length == 0) return;
            Line($"| {string.Join(" | ", columns)} |");
            Line($"|{string.Concat(columns.Select(_ => "---|"))}");
        }
        string Word(BotKind kind) => LevelGoals.BotKindWords.First(word => word.Value == kind).Key;
        string Number(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);
        double Seconds(double ticks) => ticks / GameConfig.TickRate;
        WinShare Share(IReadOnlyList<SimulatedGameResult> games) => new(games.Count(game => game.Outcome.End == GameEnd.Won), games.Count);
        string Range(WinShare share) => $"{Number(share.LowestPercent)} to {Number(share.HighestPercent)}";
        string Percent(float value) => value.ToString(CultureInfo.InvariantCulture) + "%";
        string Wanted(WinRateTarget target) => target.HighestPercent >= 100f ? $"at least {Percent(target.LowestPercent)}"
            : target.LowestPercent <= 0f ? $"at most {Percent(target.HighestPercent)}" : $"{Percent(target.LowestPercent)} to {Percent(target.HighestPercent)}";
        string Verdict(WinRateVerdict verdict) => verdict switch
        {
            WinRateVerdict.WithinWanted => "met",
            WinRateVerdict.OutsideWanted => "missed",
            WinRateVerdict.StraddlesWanted => "cannot tell",
            _ => throw new ArgumentOutOfRangeException(nameof(verdict), verdict, "unknown verdict"),
        };
        string RoomName(int index) => index < goals.Rooms.Count ? goals.Rooms[index].PlanNumber.ToString(CultureInfo.InvariantCulture) : doorways;

        Line($"# Balance check");
        Line($"");
        foreach (var fact in runFacts) Line($"- {fact}");

        Heading("## Targets", "Bot", "Difficulty", "Wanted", "Won %", "95% range", "Verdict");
        foreach (var ((bot, difficulty), games) in played)
        {
            var target = goals.WinRateTargets.FirstOrDefault(wanted => wanted.Bot == bot && wanted.Difficulty == difficulty);
            var share = Share(games);
            Line($"| {Word(bot)} | {difficulty.Name()} | {(target == null ? "reported only" : Wanted(target))} | {Number(share.WinPercent)} | {Range(share)} | {(target == null ? none : Verdict(share.VerdictAgainst(target)))} |");
        }

        Heading("## Results", "Bot", "Difficulty", "Games", "Won", "Died", "Timed out", "Won %", "Seconds to win", "Health left on a win", "Throws over a wall a game");
        foreach (var ((bot, difficulty), games) in played)
        {
            var won = games.Where(game => game.Outcome.End == GameEnd.Won).ToList();
            string time = won.Count == 0 ? none : Number(Seconds(won.Average(game => game.Outcome.Ticks)));
            string health = won.Count == 0 ? none : Number(won.Average(game => game.Outcome.HeroHp));
            double lobbed = games.Average(game => game.RoomTallies.Sum(room => room.FireballsLobbedOverWall));
            Line($"| {Word(bot)} | {difficulty.Name()} | {games.Count} | {won.Count} | {games.Count(game => game.Outcome.End == GameEnd.Died)} | {games.Count(game => game.Outcome.End == GameEnd.TimedOut)} | {Number(Share(games).WinPercent)} | {time} | {health} | {Number(lobbed)} |");
        }

        Heading("## Where games are lost");
        Line($"Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.");
        foreach (var ((bot, difficulty), games) in played)
        {
            Heading($"### {Word(bot)}, {difficulty.Name()}", "Room", "Seconds", "Deaths", "Time-outs", "Health lost", "Sword %", "Fireball %", "Lost to (health a game, deaths)");
            for (int index = 0; index <= goals.Rooms.Count; index++)
            {
                var tallies = games.Select(game => game.RoomTallies[index]).ToList();
                long sword = tallies.Sum(room => room.HitPointsTakenBySword), fire = tallies.Sum(room => room.HitPointsTakenByFireballs);
                string ShareOf(long part) => sword + fire == 0 ? none : Number(100.0 * part / (sword + fire));
                var monsters = tallies.SelectMany(room => room.HitPointsLostByMonster.Keys).Distinct().Order().Select(kind =>
                {
                    double lost = tallies.Sum(room => room.HitPointsLostByMonster.GetValueOrDefault(kind)) / (double)games.Count;
                    int killed = tallies.Sum(room => room.HeroDeathsByMonster.GetValueOrDefault(kind));
                    return $"{TypeTables.Entity(kind).Name} {Number(lost)}, {killed}";
                }).ToList();
                double health = tallies.Sum(room => room.HitPointsLostByMonster.Values.Sum()) / (double)games.Count;
                Line($"| {RoomName(index)} | {Number(Seconds(tallies.Average(room => (double)room.TicksSpent)))} | {tallies.Sum(room => room.HeroDeathsByMonster.Values.Sum())} | {tallies.Sum(room => room.TimeoutsWithHero)} | {Number(health)} | {ShareOf(sword)} | {ShareOf(fire)} | {(monsters.Count == 0 ? none : string.Join("; ", monsters))} |");
            }
        }
        return text.ToString();
    }
}
