using System;
using System.IO;
using System.IO.Abstractions;
using System.Text.Json;
using System.Text.Json.Serialization;
using Game.Bots;
using Playtest.Recording;
using Playtest.Session;

namespace Playtest.Journey;

/// <summary>Runs a journey and says pass or fail, naming the failed step. Its saves, log and inputs go to a new run folder.</summary>
public sealed class JourneyCommand(IFileSystem fileSystem, TimeProvider time, Func<ulong, string, IPlayableGame> newGame)
{
    public const string NewGameWord = "new-game";
    /// <summary>The seed a journey plays unless told otherwise.</summary>
    public const ulong DefaultSeed = 1;

    const BotKind BotSkill = BotKind.Expert;
    const string SaveFolderName = "saves";
    const string ResultFileName = "journey.json";
    const string PrintedTypeValue = "journey";

    static readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, IncludeFields = true, Converters = { new JsonStringEnumConverter() } };

    public int Run(ToolArguments arguments, TextWriter output)
    {
        var folder = RunFolder.Create(fileSystem, arguments.Out ?? RunFolder.DefaultRoot(fileSystem), time);
        ulong seed = arguments.Seed ?? DefaultSeed;
        var settings = BotSettings.For(BotSkill);
        var result = RunJourneyWithLog(folder, seed, settings);
        fileSystem.File.WriteAllText(fileSystem.Path.Combine(folder.Path, ResultFileName),
            JsonSerializer.Serialize(new { journey = NewGameWord, seed, bot = BotSkill.ToString(), settings, result }, _json));
        SessionProtocol.Write(output, new
        {
            type = PrintedTypeValue,
            journey = NewGameWord,
            passed = result.Succeeded,
            failedStep = result.FailedStepName,
            reason = result.Reason,
            seed,
            ticks = result.FirstLevelTicks,
            inputs = result.FrameInputs.Count,
            stateHash = result.FinalStateHash,
            unintendedTouches = result.UnintendedTouches.Count,
            folder = folder.Path,
        });
        return result.Succeeded ? PlaytestCommand.Passed : PlaytestCommand.Failed;
    }

    JourneyResult RunJourneyWithLog(RunFolder folder, ulong seed, BotSettings settings)
    {
        using var gameLog = fileSystem.File.CreateText(folder.GameLogPath);
        var previous = Console.Out;
        Console.SetOut(gameLog); // the game's own lines must not mix with the result
        try
        {
            var game = newGame(seed, fileSystem.Path.Combine(folder.Path, SaveFolderName));
            using var owned = game as IDisposable;
            return new NewGameJourney(game, settings).PlayAndReport();
        }
        finally
        {
            Console.SetOut(previous);
        }
    }
}
