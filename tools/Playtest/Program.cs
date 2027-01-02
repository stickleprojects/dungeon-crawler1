// The AI playtester (docs/plan-playtest-ai.md). Start it through run.sh, which gives it a private display.
using System;
using System.IO.Abstractions;
using Game.Client;
using Game.Client.Maps;
using Playtest.Journey;
using Playtest.Session;
using Playtest;
using Playtest.Ai;

var fileSystem = new FileSystem();
var output = Console.Out; // held before the command points the console at the run's game.log
try
{
    return new PlaytestCommand(fileSystem, TimeProvider.System, request => new HeldGame(request, fileSystem),
        model => new ClaudeCodeModel(model, fileSystem, (start, input) => ClientProcess.Run(start, input, ClientProcess.AnswerWithin)),
        (seed, saveFolder, mapFileNames) => HeldGame.CreateFromStartScreen(seed, saveFolder, fileSystem,
            new JourneyLevelFiles(FolderLevelFiles.BesideExecutable(), mapFileNames))).Run(args, Console.In, output);
}
catch (InputFormatException error)
{
    Console.Error.WriteLine($"playtest: {error.Message}");
    return PlaytestCommand.Failed;
}
