using System;
using System.IO;
using System.IO.Abstractions;
using Playtest.Gates;

namespace Playtest;

/// <summary>Runs what the command line asks for. The protocol and results go to <paramref name="output"/>; the game's own console lines go to the run's game.log.</summary>
public sealed class PlaytestCommand(IFileSystem fileSystem, TimeProvider time, Func<string?, IHeldGame> newGame)
{
    public const int Passed = 0, Failed = 1;

    public int Run(string[] args, TextReader input, TextWriter output)
    {
        var arguments = ToolArguments.Parse(args);
        return arguments.Command == ToolCommand.Replay ? Replay(arguments, output) : Play(arguments, input, output);
    }

    int Play(ToolArguments arguments, TextReader input, TextWriter output)
    {
        var folder = RunFolder.Create(fileSystem, arguments.Out ?? RunFolder.DefaultRoot(fileSystem), time);
        using var gameLog = fileSystem.File.CreateText(folder.GameLogPath);
        using var console = new ConsoleTo(gameLog);
        var game = newGame(arguments.Map);
        using var owned = game as IDisposable;
        using var log = new RunLog(fileSystem, folder.LogPath);
        var session = new PlaySession(game, log, Referee.Standard(game.Identity.Density), folder, arguments.DelayTicks, arguments.HashIntervalTicks);
        string? gate = arguments.Command == ToolCommand.Session
            ? SessionProtocol.Run(session, input, output)
            : PlayScripted(session, new ScriptedPlayer(), arguments.MaxTurns);
        SessionProtocol.Write(output, new { type = "done", folder = folder.Path, stoppedBy = gate });
        return gate == null ? Passed : Failed;
    }

    /// <returns>The failed gate's name, or null.</returns>
    static string? PlayScripted(PlaySession session, IPlayer player, int maxTurns)
    {
        var reply = session.Start();
        while (reply.Failure == null && reply.Turn < maxTurns)
        {
            var next = player.Next(reply.Picture);
            if (next is PlayerInput.Quit) break;
            reply = session.Play(next);
        }
        session.End();
        return reply.Failure?.Gate;
    }

    int Replay(ToolArguments arguments, TextWriter output)
    {
        var record = RunRecord.Read(fileSystem, fileSystem.Path.Combine(arguments.Folder!, RunFolder.LogName));
        using var console = new ConsoleTo(TextWriter.Null);
        var game = newGame(record.Header.Identity.Map);
        using var owned = game as IDisposable;
        var result = Replayer.Replay(game, record);
        bool match = result.FirstDifferentTick == null;
        SessionProtocol.Write(output, new { type = "replay", match, firstDifferentTick = result.FirstDifferentTick, hashes = result.HashesCompared, ticks = result.Ticks });
        return match ? Passed : Failed;
    }

    /// <summary>Sends the console elsewhere until disposed, so the game's lines never mix with the protocol.</summary>
    sealed class ConsoleTo : IDisposable
    {
        readonly TextWriter _previous = Console.Out;

        public ConsoleTo(TextWriter writer) => Console.SetOut(writer);

        public void Dispose() => Console.SetOut(_previous);
    }
}
