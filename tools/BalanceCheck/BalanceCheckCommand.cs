using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO.Abstractions;
using System.Linq;
using Game.Bots;
using Game.Client;
using Game.Client.Diagnostics;
using Game.Client.Diagnostics.Stress;
using Game.Client.Maps;
using Game.Core.Balancing;

namespace BalanceCheck;

/// <summary>Carries out one balance check: reads what was asked, has the games played and writes the report.</summary>
public sealed class BalanceCheckCommand(IFileSystem fileSystem, ILevelFiles levels, BuildStamp build)
{
    public int Run(string[] args, int tickLimit = BotGame.TickLimit)
    {
        var clock = Stopwatch.StartNew();
        var asked = RunArguments.Parse(args);
        var goals = LevelGoals.Parse(fileSystem.File.ReadAllText(asked.LevelGoalsPath));
        string shipped = levels.ReadText(BalanceFile.ShippedName), balanceText = shipped;
        var changes = new List<string>();
        if (asked.ProposedBalancePath != null)
        {
            balanceText = fileSystem.File.ReadAllText(asked.ProposedBalancePath);
            BalanceChangeLimits.Parse(fileSystem.File.ReadAllText(asked.LimitsPath!)).ThrowIfBreaksLimit(shipped, balanceText);
            changes.AddRange(BalanceChangeLimits.ListChangedSettings(BalanceSettings.Parse(shipped), BalanceSettings.Parse(balanceText)));
        }

        string mapPath = asked.MapPath ?? goals.MapPath;
        // Parsed afresh for every game: a map keeps what it works out, so games on several threads cannot share one.
        var map = Rooms.Load(mapPath, fileSystem, levels);
        var played = new List<KeyValuePair<(BotKind, Difficulty), IReadOnlyList<SimulatedGameResult>>>();
        foreach (var bot in asked.BotsToRun)
            foreach (var difficulty in asked.DifficultiesToRun)
            {
                var balance = Balance.Parse(balanceText, difficulty);
                map.ToSetup(asked.FirstSeed, balance); // a map this balance cannot play is refused here, by name
                var games = SeededPlaythroughs.PlayGames(seed => Rooms.Load(mapPath, fileSystem, levels).ToSetup(seed, balance),
                    asked.ApplyOverrides(BotSettings.For(bot)), goals.Rooms, asked.FirstSeed, asked.GamesPerPairing, asked.MaxConcurrentGames, tickLimit);
                played.Add(KeyValuePair.Create((bot, difficulty), games));
            }

        ulong lastSeed = asked.FirstSeed + (ulong)asked.GamesPerPairing - 1;
        var facts = new List<string>
        {
            StressInfo.MapKeys(fileSystem.Path.GetFileName(mapPath), map),
            StressInfo.BalanceKey(Balance.Parse(balanceText).Hash) + (asked.ProposedBalancePath == null ? " (shipped)" : " (proposed)"),
            string.Create(CultureInfo.InvariantCulture, $"seeds {asked.FirstSeed} to {lastSeed}, {asked.GamesPerPairing} games a bot and difficulty"),
        };
        facts.AddRange(changes.Select(change => "changed " + change));
        if (asked.OverrideRequest != null) facts.Add("bot settings changed, for every bot played: " + asked.OverrideRequest);
        // The two lines that may differ between two runs of the same check.
        facts.Add($"Commit: {build.Commit}");
        facts.Add(string.Create(CultureInfo.InvariantCulture, $"Took: {clock.Elapsed.TotalSeconds:0.0} s, up to {asked.MaxConcurrentGames} games at once"));
        fileSystem.File.WriteAllText(asked.MarkdownReportPath, MarkdownReport.RenderRunResults(goals, facts, played));
        if (asked.OutcomeReasonsReportPath != null)
            fileSystem.File.WriteAllText(asked.OutcomeReasonsReportPath, OutcomeDriversReport.Render(facts, played));
        return 0;
    }
}
