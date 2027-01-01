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

/// <summary>
/// Runs journeys and says pass or fail for each, naming its failed step. Each journey's saves, logs and pictures go to its own folder
/// of a new run folder.
/// </summary>
/// <param name="newGame">Opens a player's game: the seed of a new game, the folder of its saves and the journey's maps.</param>
public sealed class JourneyCommand(IFileSystem fileSystem, TimeProvider time, Func<ulong, string, IReadOnlyList<string>, IPlayableGame> newGame)
{
    public const string AllWord = "all";
    /// <summary>The seed a journey plays unless told otherwise.</summary>
    public const ulong DefaultSeed = 1;

    /// <summary>Every journey, in the order <see cref="AllWord"/> runs them.</summary>
    static readonly IReadOnlyList<Func<IJourney>> All =
        [() => new NewGameJourney(), () => new RetryJourney(), () => new ContinueJourney(), () => new PotionChestJourney(), () => new AllAttacksJourney()];

    const string SaveFolderName = "saves";
    const string ResultFileName = "journey.json";
    const string PrintedTypeValue = "journey";

    static readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, IncludeFields = true, Converters = { new JsonStringEnumConverter() } };

    /// <summary>The journeys a word asks for, new ones; a word that is none throws.</summary>
    public static IReadOnlyList<IJourney> ParseJourneys(string? word)
    {
        var journeys = All.Select(make => make()).ToList();
        var asked = word == AllWord ? journeys : journeys.Where(journey => journey.Word == word).ToList();
        return asked.Count > 0 ? asked : throw new InputFormatException(ToolArguments.JourneyWord,
            $"'{word}' is not {string.Join(", ", journeys.Select(journey => journey.Word))} or {AllWord}");
    }

    public int Run(ToolArguments arguments, TextWriter output)
    {
        var folder = RunFolder.Create(fileSystem, arguments.Out ?? RunFolder.DefaultRoot(fileSystem), time);
        ulong seed = arguments.Seed ?? DefaultSeed;
        int exit = PlaytestCommand.Passed;
        foreach (var journey in arguments.Journeys)
        {
            if (!RunOne(journey, fileSystem.Path.Combine(folder.Path, journey.Word), seed, output)) exit = PlaytestCommand.Failed;
        }
        return exit;
    }

    bool RunOne(IJourney journey, string folder, ulong seed, TextWriter output)
    {
        var result = RunJourneyWithLog(journey, folder, seed);
        var settings = journey.Bot is BotKind bot ? BotSettings.For(bot) : null;
        fileSystem.File.WriteAllText(fileSystem.Path.Combine(folder, ResultFileName),
            JsonSerializer.Serialize(new { journey = journey.Word, seed, bot = journey.Bot, settings, result }, _json));
        SessionProtocol.Write(output, new
        {
            type = PrintedTypeValue,
            journey = journey.Word,
            passed = result.Succeeded,
            failedStep = result.FailedStepName,
            reason = result.Reason,
            seed,
            ticks = result.FirstLevelTicks,
            inputs = result.FrameInputs.Count,
            stateHash = result.FinalStateHash,
            unintendedTouches = result.UnintendedTouches.Count,
            folder,
        });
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
