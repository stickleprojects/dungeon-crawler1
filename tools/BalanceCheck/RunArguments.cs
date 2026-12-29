using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Bots;
using Game.Client;
using Game.Core.Balancing;
using Game.Desktop;

namespace BalanceCheck;

/// <summary>What the command line asks of the balance check.</summary>
/// <param name="MapPath">The map to play; null for the one the goals file names.</param>
/// <param name="ProposedBalancePath">Balance numbers to try in place of the shipped ones; null for the shipped ones.</param>
/// <param name="LimitsPath">How far proposed numbers may differ; null only without proposed numbers.</param>
public sealed record RunArguments(string? MapPath, string? ProposedBalancePath, string LevelGoalsPath, string? LimitsPath,
    int GamesPerPairing, ulong FirstSeed, IReadOnlyList<BotKind> BotsToRun, IReadOnlyList<Difficulty> DifficultiesToRun,
    int MaxConcurrentGames, string MarkdownReportPath)
{
    /// <summary>Where to write the diagnostics report; null to write none.</summary>
    public string? OutcomeReasonsReportPath { get; init; }

    /// <summary>The changes to the bots' settings as typed; null for the shipped bots.</summary>
    public string? OverrideRequest { get; init; }

    /// <summary>A bot's settings as this run plays them.</summary>
    public Func<BotSettings, BotSettings> ApplyOverrides { get; init; } = settings => settings;

    public static RunArguments Parse(string[] args)
    {
        const string map = "--map", balance = "--balance", targets = "--targets", limits = "--limits", games = "--games";
        const string firstSeed = "--first-seed", bots = "--bots", difficulties = "--difficulties", jobs = "--jobs", report = "--out";
        const string diagnostics = "--diagnostics", botSettings = "--bot-settings";
        const int defaultGames = 200, defaultFirstSeed = 1;
        const char listSeparator = ',';
        var line = new ArgumentLine(args, [], [map, balance, targets, limits, games, firstSeed, bots, difficulties, jobs, report, diagnostics, botSettings]);

        string Property(string option) => option.TrimStart('-');
        string Required(string option) => line.Value(option) ?? throw new InputFormatException(Property(option), "is missing");
        int Count(string option, int fallback)
        {
            string? text = line.Value(option);
            if (text == null) return fallback;
            int count = InputNumber.Convert(Property(option), text, value => int.Parse(value, CultureInfo.InvariantCulture));
            return count > 0 ? count : throw new InputFormatException(Property(option), $"{count} is less than 1");
        }
        IReadOnlyList<T> Listed<T>(string option, IReadOnlyList<T> all, Func<string, T> named)
        {
            string? text = line.Value(option);
            if (text == null) return all;
            var chosen = text.Split(listSeparator).Select(named).ToList();
            return chosen.Count == chosen.Distinct().Count() ? chosen : throw new InputFormatException(Property(option), $"'{text}' names one twice");
        }

        var botsToRun = Listed(bots, Enum.GetValues<BotKind>(), word => LevelGoals.BotKindWords.TryGetValue(word, out var bot) ? bot
            : throw new InputFormatException(Property(bots), $"'{word}' is not one of {string.Join(", ", LevelGoals.BotKindWords.Keys)}"));
        var difficultiesToRun = Listed(difficulties, Enum.GetValues<Difficulty>(), word => Difficulties.TryParse(word, out var difficulty) ? difficulty
            : throw new InputFormatException(Property(difficulties), $"'{word}' is not {Difficulties.Choices}"));
        string? proposed = line.Value(balance);
        string seed = line.Value(firstSeed) ?? defaultFirstSeed.ToString(CultureInfo.InvariantCulture);
        string? overrides = line.Value(botSettings);
        var run = new RunArguments(line.Value(map), proposed, Required(targets), proposed == null ? line.Value(limits) : Required(limits),
            Count(games, defaultGames), InputNumber.Convert(Property(firstSeed), seed, value => ulong.Parse(value, CultureInfo.InvariantCulture)),
            botsToRun, difficultiesToRun, Count(jobs, Math.Max(1, Environment.ProcessorCount / 2)), Required(report))
        {
            OutcomeReasonsReportPath = line.Value(diagnostics),
            OverrideRequest = overrides,
        };
        return overrides == null ? run : run with { ApplyOverrides = BotOverrideParser.Parse(overrides) };
    }
}
