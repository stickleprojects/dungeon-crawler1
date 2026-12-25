using Game.Client;
using Game.Desktop;

namespace Playtest;

public enum ToolCommand { Session, Scripted, Replay, Playback }

/// <summary>What the command line asks of the playtester.</summary>
/// <param name="Folder">The run folder to replay or play back; null for the other commands.</param>
public sealed record ToolArguments(ToolCommand Command, string? Map, int DelayTicks, int HashIntervalTicks, string? Out, int MaxTurns, string? Folder)
{
    public const string SessionWord = "session", ScriptedWord = "scripted", ReplayWord = "replay", PlaybackWord = "playback";
    public const string MapOption = "--map", DelayOption = "--delay-ticks", HashOption = "--hash-interval", OutOption = "--out", TurnsOption = "--max-turns";
    public const int DefaultDelayTicks = 8, DefaultHashIntervalTicks = 30, DefaultMaxTurns = 200;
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
            _ => throw new InputFormatException(CommandProperty, $"'{word}' is not {SessionWord}, {ScriptedWord}, {ReplayWord} or {PlaybackWord}"),
        };
        if (command is ToolCommand.Replay or ToolCommand.Playback)
        {
            if (args.Length != 2) throw new InputFormatException(word, "needs the run folder and nothing else");
            return new ToolArguments(command, null, DefaultDelayTicks, DefaultHashIntervalTicks, null, DefaultMaxTurns, args[1]);
        }
        var line = new ArgumentLine(args[1..], [], [MapOption, DelayOption, HashOption, OutOption, TurnsOption]);
        return new ToolArguments(command, line.Value(MapOption), Number(line, DelayOption, DefaultDelayTicks, 0), Number(line, HashOption, DefaultHashIntervalTicks, 1),
            line.Value(OutOption), Number(line, TurnsOption, DefaultMaxTurns, 1), null);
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
