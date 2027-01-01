using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client;
using Game.Core.Balancing;
using Playtest.Recording;
using Playtest.Session;
using Playtest.Ai;
using Playtest.Journey;
using Playtest.Playback;
using Playtest.Review;
using System.IO;
using System.IO.Abstractions;
using Playtest.Gates;

namespace Playtest;

/// <summary>Runs what the command line asks for. The protocol and results go to <paramref name="output"/>; the game's own console lines go to the run's game.log.</summary>
public sealed class PlaytestCommand(IFileSystem fileSystem, TimeProvider time, Func<GameRequest, IHeldGame> newGame, Func<string, IModel> newModel,
    Func<ulong, string, IReadOnlyList<string>, IPlayableGame> newPlayableGame)
{
    public const int Passed = 0, Failed = 1;

    /// <summary>New ones for each playback: they remember earlier frames.</summary>
    static IReadOnlyList<IDetector> Detectors(Balance balance) => [new PictureDetector(), new MotionDetector(balance), new AnimationDetector()];

    public int Run(string[] args, TextReader input, TextWriter output)
    {
        var arguments = ToolArguments.Parse(args);
        return arguments.Command switch
        {
            ToolCommand.Replay => Replay(arguments, output),
            ToolCommand.Playback => PlayBack(arguments, output),
            ToolCommand.Review => Review(arguments, output),
            ToolCommand.Journey => new JourneyCommand(fileSystem, time, newPlayableGame).Run(arguments, output),
            _ => Play(arguments, input, output),
        };
    }

    int Play(ToolArguments arguments, TextReader input, TextWriter output)
    {
        var folder = RunFolder.Create(fileSystem, arguments.Out ?? RunFolder.DefaultRoot(fileSystem), time);
        using var gameLog = fileSystem.File.CreateText(folder.GameLogPath);
        using var console = new ConsoleTo(gameLog);
        var game = newGame(new GameRequest(arguments.Map, arguments.Seed, arguments.Difficulty));
        using var owned = game as IDisposable;
        var model = arguments.Command == ToolCommand.Ai ? newModel(arguments.Model) : null;
        using var ownedModel = model as IDisposable;
        var player = model == null ? null : new AiPlayer(model, arguments.Model, fileSystem, folder.AiPath, arguments.MaxCostUsd);
        string? gate = Play(arguments, folder, game, player, input, output);
        WriteReport(folder.Path, RunRecord.Read(fileSystem, folder.LogPath), playback: null);
        var ai = player?.Run;
        if (ai == null) SessionProtocol.Write(output, new { type = "done", folder = folder.Path, stoppedBy = gate });
        else SessionProtocol.Write(output, new { type = "done", folder = folder.Path, stoppedBy = gate, ended = ai.Ended, asks = ai.Asks.Count, inputTokens = ai.InputTokens(), outputTokens = ai.OutputTokens(), costUsd = ai.CostUsd() });
        return gate == null && player?.Failed != true ? Passed : Failed;
    }

    /// <returns>The failed gate's name, or null. The log is closed on return.</returns>
    string? Play(ToolArguments arguments, RunFolder folder, IHeldGame game, AiPlayer? ai, TextReader input, TextWriter output)
    {
        using var log = new RunLog(fileSystem, folder.LogPath);
        var session = new PlaySession(game, log, Referee.Standard(game.Identity.Density), folder, arguments.DelayTicks, arguments.HashIntervalTicks);
        if (ai != null) return PlayAi(session, ai, arguments.MaxTurns);
        if (arguments.Command == ToolCommand.Session) return SessionProtocol.Run(session, input, output);
        var scripted = new ScriptedPlayer();
        return PlayTurns(session, reply => scripted.Next(reply.Picture), arguments.MaxTurns).Failure?.Gate;
    }

    static string? PlayAi(PlaySession session, AiPlayer ai, int maxTurns)
    {
        var last = PlayTurns(session, ai.Next, maxTurns);
        ai.End(last.Failure != null ? $"the {last.Failure.Gate} gate" : last.LevelCleared ? AiPlayer.ClearedEnd : AiPlayer.TurnEnd);
        return last.Failure?.Gate;
    }

    void WriteReport(string folder, RunRecord record, PlaybackResult? playback, ReviewRun? review = null) =>
        fileSystem.File.WriteAllText(fileSystem.Path.Combine(folder, RunFolder.ReportName),
            RunReport.Of(record, playback, AiRun.Read(fileSystem, fileSystem.Path.Combine(folder, RunFolder.AiName)), review));

    /// <summary>Plays until the player stops, a gate fails, the level is cleared or the turns run out.</summary>
    /// <returns>The last turn's reply.</returns>
    static TurnReply PlayTurns(PlaySession session, Func<TurnReply, PlayerInput?> player, int maxTurns)
    {
        var reply = session.Start();
        while (reply.Failure == null && !reply.LevelCleared && reply.Turn < maxTurns)
        {
            var next = player(reply);
            if (next is null or PlayerInput.Quit) break;
            reply = session.Play(next);
        }
        session.End();
        return reply;
    }

    int Replay(ToolArguments arguments, TextWriter output)
    {
        var record = RunRecord.Read(fileSystem, fileSystem.Path.Combine(arguments.Folder!, RunFolder.LogName));
        using var console = new ConsoleTo(TextWriter.Null);
        var game = newGame(TheGameOf(record));
        using var owned = game as IDisposable;
        var result = Replayer.Replay(game, record);
        bool match = result.FirstDifferentTick == null;
        SessionProtocol.Write(output, new { type = "replay", match, firstDifferentTick = result.FirstDifferentTick, hashes = result.HashesCompared, ticks = result.Ticks });
        return match ? Passed : Failed;
    }

    static GameRequest TheGameOf(RunRecord record) => new(record.Header.Identity.Map, record.Header.Identity.Seed, record.Header.Identity.Difficulty, record.Header.Identity.HeroAtStart);

    /// <summary>Writes the report and the strips into the run's folder. It fails on any finding, or a replay that went another way.</summary>
    int PlayBack(ToolArguments arguments, TextWriter output)
    {
        string folder = arguments.Folder!;
        var record = RunRecord.Read(fileSystem, fileSystem.Path.Combine(folder, RunFolder.LogName));
        using var console = new ConsoleTo(TextWriter.Null);
        var game = newGame(TheGameOf(record));
        using var owned = game as IDisposable;
        string clips = fileSystem.Path.Combine(folder, RunFolder.ClipsName);
        // Strips of an earlier playback would be taken for this one's.
        if (fileSystem.Directory.Exists(clips)) fileSystem.Directory.Delete(clips, recursive: true);
        fileSystem.Directory.CreateDirectory(clips);
        fileSystem.File.Delete(fileSystem.Path.Combine(folder, RunFolder.ReviewName));
        var result = PlaybackRun.Play(game, record, Detectors(game.Balance), (name, strip) => game.SavePicture(fileSystem.Path.Combine(clips, name), strip));
        string report = fileSystem.Path.Combine(folder, RunFolder.PlaybackReportName);
        result.Write(fileSystem, report);
        WriteReport(folder, record, result);
        bool match = result.Replay.FirstDifferentTick == null;
        SessionProtocol.Write(output, new { type = "playback", match, frames = result.Frames, findings = result.Findings.Count, report });
        return match && result.Findings.Count == 0 ? Passed : Failed;
    }

    /// <summary>A model looks at the strips of a played back run. It fails on any fault it sees, or a strip or finding it did not judge.</summary>
    int Review(ToolArguments arguments, TextWriter output)
    {
        string folder = arguments.Folder!;
        var record = RunRecord.Read(fileSystem, fileSystem.Path.Combine(folder, RunFolder.LogName));
        var playback = PlaybackResult.Read(fileSystem, fileSystem.Path.Combine(folder, RunFolder.PlaybackReportName));
        // The strips of another game than the one played are not worth paying for.
        if (playback.Replay.FirstDifferentTick != null) throw new InputFormatException(RunFolder.PlaybackReportName, $"the replay went another way at tick {playback.Replay.FirstDifferentTick}");
        var model = newModel(arguments.Model);
        using var owned = model as IDisposable;
        string path = fileSystem.Path.Combine(folder, RunFolder.ReviewName);
        var review = new Reviewer(model, arguments.Model, fileSystem, folder, arguments.MaxCostUsd).Review(playback);
        WriteReport(folder, record, playback, review);
        int faults = review.Verdicts.Count(verdict => verdict.Verdict == Verdict.Fault);
        int withoutStrip = playback.Findings.Count(found => found.Clip == null);
        SessionProtocol.Write(output, new { type = "review", ended = review.Ended, strips = review.Verdicts.Count, faults, withoutStrip, asks = review.Asks.Count, inputTokens = review.InputTokens(), outputTokens = review.OutputTokens(), costUsd = review.CostUsd(), report = path });
        return review.Ended == Reviewer.DoneEnd && faults == 0 && withoutStrip == 0 ? Passed : Failed;
    }

    /// <summary>Sends the console elsewhere until disposed, so the game's lines never mix with the protocol.</summary>
    sealed class ConsoleTo : IDisposable
    {
        readonly TextWriter _previous = Console.Out;

        public ConsoleTo(TextWriter writer) => Console.SetOut(writer);

        public void Dispose() => Console.SetOut(_previous);
    }
}
