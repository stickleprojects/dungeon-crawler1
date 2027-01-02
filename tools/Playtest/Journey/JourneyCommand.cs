using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Game.Bots;
using Game.Client;
using Playtest.Recording;
using Playtest.Session;

namespace Playtest.Journey;

/// <summary>The line printed for one journey.</summary>
/// <param name="Type">Always <see cref="ToolArguments.JourneyWord"/>, which tells it from the tool's other lines.</param>
/// <param name="FailedStep">Null when it passed, as is <paramref name="Reason"/>.</param>
/// <param name="Ticks">The ticks the bot's level took; 0 where no bot played.</param>
/// <param name="Inputs">How many pointer events were given.</param>
public sealed record JourneyResultLine(string Type, string Journey, bool Passed, string? FailedStep, string? Reason, ulong Seed, int Ticks, int Inputs,
    ulong StateHash, int UnintendedTouches, string Folder);

/// <summary>The file kept in a journey's folder.</summary>
/// <param name="Bot">Null where no bot played, as is <paramref name="Settings"/>.</param>
public sealed record JourneyRunDetail(string Journey, ulong Seed, BotKind? Bot, BotSettings? Settings, JourneyResult Result);

/// <summary>
/// Runs journeys and says pass or fail for each, naming its failed step. Each journey's saves, logs and pictures go to its own folder
/// of a new run folder.
/// </summary>
/// <param name="newGame">Opens a player's game: the seed of a new game, the folder of its saves and the journey's maps.</param>
public sealed class JourneyCommand(IFileSystem fileSystem, TimeProvider time, Func<ulong, string, IReadOnlyList<string>, IPlayableGame> newGame)
{
    public const string AllKeyword = "all";
    public const string ResultFileName = "journey.json";
    /// <summary>The seed a journey plays unless told otherwise.</summary>
    public const ulong DefaultSeed = 1;

    const string SaveFolderName = "saves";

    /// <summary>The format of the result file and the printed lines.</summary>
    public static readonly JsonSerializerOptions OutputJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, IncludeFields = true, Converters = { new JsonStringEnumConverter() } };

    /// <summary>The journeys an id asks for, new ones; an id that is none throws.</summary>
    public static IReadOnlyList<IJourney> ParseJourneys(string? id)
    {
        var journeys = JourneyCatalog.All();
        var asked = id == AllKeyword ? journeys : journeys.Where(journey => journey.Id == id).ToList();
        return asked.Count > 0 ? asked : throw new InputFormatException(ToolArguments.JourneyWord,
            $"'{id}' is not {string.Join(", ", journeys.Select(journey => journey.Id))} or {AllKeyword}");
    }

    public int Run(ToolArguments arguments, TextWriter output)
    {
        var folder = RunFolder.Create(fileSystem, arguments.Out ?? RunFolder.DefaultRoot(fileSystem), time);
        ulong seed = arguments.Seed ?? DefaultSeed;
        int exit = PlaytestCommand.Passed;
        foreach (var journey in arguments.Journeys)
        {
            if (!RunOne(journey, fileSystem.Path.Combine(folder.Path, journey.Id), seed, output)) exit = PlaytestCommand.Failed;
        }
        return exit;
    }

    bool RunOne(IJourney journey, string folder, ulong seed, TextWriter output)
    {
        var result = RunJourneyWithLog(journey, folder, seed);
        var settings = journey.Bot is BotKind bot ? BotSettings.For(bot) : null;
        fileSystem.File.WriteAllText(fileSystem.Path.Combine(folder, ResultFileName),
            JsonSerializer.Serialize(new JourneyRunDetail(journey.Id, seed, journey.Bot, settings, result), OutputJson));
        var line = new JourneyResultLine(ToolArguments.JourneyWord, journey.Id, result.Succeeded, result.FailedStepName, result.Reason, seed,
            result.FirstLevelTicks, result.FrameInputs.Count, result.FinalStateHash, result.UnintendedTouches.Count, folder);
        output.WriteLine(JsonSerializer.Serialize(line, OutputJson));
        output.Flush();
        return result.Succeeded;
    }

    JourneyResult RunJourneyWithLog(IJourney journey, string folder, ulong seed)
    {
        var recorder = new StepRecorder(fileSystem, folder);
        using var gameLog = fileSystem.File.CreateText(fileSystem.Path.Combine(folder, RunFolder.GameLogName));
        var previous = Console.Out;
        Console.SetOut(gameLog); // the game's own lines must not mix with the result
        try
        {
            string saves = fileSystem.Path.Combine(folder, SaveFolderName);
            using var run = new JourneyRun(() => newGame(seed, saves, journey.MapFileNames), recorder);
            return run.PlayAndReport(journey);
        }
        finally
        {
            Console.SetOut(previous);
        }
    }
}
