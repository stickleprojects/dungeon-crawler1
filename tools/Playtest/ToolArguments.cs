using System.Collections.Generic;
using System.Globalization;
using Game.Client;
using Game.Core.Balancing;
using Game.Desktop;
using Playtest.Journey;

namespace Playtest;

public enum ToolCommand { Session, Scripted, Replay, Playback, Ai, Review, Journey }

/// <summary>What the command line asks of the playtester.</summary>
/// <param name="Folder">The run folder to replay, play back or review; null for the other commands.</param>
public sealed record ToolArguments(ToolCommand Command, string? Map, int DelayTicks, int HashIntervalTicks, string? Out, int MaxTurns, string? Folder,
    double MaxCostUsd = ToolArguments.DefaultMaxCostUsd, string Model = ToolArguments.DefaultModel, ulong? Seed = null, Difficulty? Difficulty = null)
{
    /// <summary>The journeys to run, new ones; none for the other commands.</summary>
    public IReadOnlyList<IJourney> Journeys { get; init; } = [];

    public const string SessionWord = "session", ScriptedWord = "scripted", ReplayWord = "replay", PlaybackWord = "playback", AiWord = "ai", ReviewWord = "review", JourneyWord = "journey";
    public const string MapOption = "--map", DelayOption = "--delay-ticks", HashOption = "--hash-interval", OutOption = "--out", TurnsOption = "--max-turns";
    public const string CostOption = "--max-cost-usd", ModelOption = "--model";
    public const string SeedOption = "--seed", DifficultyOption = "--difficulty";
    public const int DefaultDelayTicks = 8, DefaultHashIntervalTicks = 30, DefaultMaxTurns = 200;
    /// <summary>The AI player's limits unless told otherwise: every turn costs money.</summary>
    public const int DefaultAiMaxTurns = 40;
    public const double DefaultMaxCostUsd = 0.10;
    /// <summary>The cheaper model that plays; a stronger one reviews.</summary>
    public const string DefaultModel = "haiku";
    /// <summary>The stronger model that reviews.</summary>
    public const string DefaultReviewModel = "sonnet";
    public const double DefaultReviewMaxCostUsd = 0.75;
    /// <summary>The Property of errors about the first word.</summary>
    public const string CommandProperty = "command";

    public static ToolArguments Parse(string[] args)
    {
        string word = args.Length > 0 ? args[0] : "";
        var command = word switch
        {
            SessionWord => ToolCommand.Session,
            ScriptedWord => ToolCommand.Scripted,
            ReplayWord => ToolCommand.Replay,
            PlaybackWord => ToolCommand.Playback,
            AiWord => ToolCommand.Ai,
            ReviewWord => ToolCommand.Review,
            JourneyWord => ToolCommand.Journey,
            _ => throw new InputFormatException(CommandProperty, $"'{word}' is not {SessionWord}, {ScriptedWord}, {ReplayWord}, {PlaybackWord}, {AiWord}, {ReviewWord} or {JourneyWord}"),
        };
        if (command == ToolCommand.Journey)
        {
            var journeys = JourneyCommand.ParseJourneys(args.Length > 1 ? args[1] : null);
            var rest = new ArgumentLine(args[2..], [], [OutOption, SeedOption]);
            return new ToolArguments(command, null, DefaultDelayTicks, DefaultHashIntervalTicks, rest.Value(OutOption), DefaultMaxTurns, null, Seed: WorldSeed(rest)) { Journeys = journeys };
        }
        if (command is ToolCommand.Replay or ToolCommand.Playback)
        {
            if (args.Length != 2) throw new InputFormatException(word, "needs the run folder and nothing else");
            return new ToolArguments(command, null, DefaultDelayTicks, DefaultHashIntervalTicks, null, DefaultMaxTurns, args[1]);
        }
        if (command == ToolCommand.Review)
        {
            if (args.Length < 2) throw new InputFormatException(word, "needs the run folder");
            var rest = new ArgumentLine(args[2..], [], [CostOption, ModelOption]);
            return new ToolArguments(command, null, DefaultDelayTicks, DefaultHashIntervalTicks, null, DefaultMaxTurns, args[1],
                Cost(rest, DefaultReviewMaxCostUsd), rest.Value(ModelOption) ?? DefaultReviewModel);
        }
        bool ai = command == ToolCommand.Ai;
        string[] options = [MapOption, DelayOption, HashOption, OutOption, TurnsOption, SeedOption, DifficultyOption];
        var line = new ArgumentLine(args[1..], [], ai ? [.. options, CostOption, ModelOption] : options);
        return new ToolArguments(command, line.Value(MapOption), Number(line, DelayOption, DefaultDelayTicks, 0), Number(line, HashOption, DefaultHashIntervalTicks, 1),
            line.Value(OutOption), Number(line, TurnsOption, ai ? DefaultAiMaxTurns : DefaultMaxTurns, 1), null, ai ? Cost(line, DefaultMaxCostUsd) : DefaultMaxCostUsd, (ai ? line.Value(ModelOption) : null) ?? DefaultModel,
            WorldSeed(line), WorldDifficulty(line));
    }

    static ulong? WorldSeed(ArgumentLine line)
    {
        string? text = line.Value(SeedOption);
        return text == null ? null : InputNumber.Convert(SeedOption.TrimStart('-'), text, value => ulong.Parse(value, CultureInfo.InvariantCulture));
    }

    static Difficulty? WorldDifficulty(ArgumentLine line)
    {
        string? text = line.Value(DifficultyOption);
        if (text == null) return null;
        return Difficulties.TryParse(text, out var difficulty) ? difficulty
            : throw new InputFormatException(DifficultyOption.TrimStart('-'), $"'{text}' is not {Difficulties.Choices}");
    }

    static double Cost(ArgumentLine line, double fallback)
    {
        string? text = line.Value(CostOption);
        if (text == null) return fallback;
        string property = CostOption.TrimStart('-');
        double cost = InputNumber.Convert(property, text, value => double.Parse(value, CultureInfo.InvariantCulture));
        return double.IsFinite(cost) && cost > 0 ? cost : throw new InputFormatException(property, $"{text} is not more than 0");
    }

    static int Number(ArgumentLine line, string option, int fallback, int least)
    {
        string? text = line.Value(option);
        if (text == null) return fallback;
        string property = option.TrimStart('-');
        int number = InputNumber.Convert(property, text, int.Parse);
        return number >= least ? number : throw new InputFormatException(property, $"{number} is less than {least}");
    }
}
