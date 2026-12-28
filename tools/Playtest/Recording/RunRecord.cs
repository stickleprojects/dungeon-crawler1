using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using Game.Client;
using Game.Client.Input;
using Game.Client.Runs;
using Playtest.Session;

namespace Playtest.Recording;

/// <summary>A run log read back and checked: the game it ran on, what was done at each tick and the hashes to meet.</summary>
public sealed record RunRecord(LogEntry.Header Header, IReadOnlyDictionary<int, HeldStep> Inputs, IReadOnlyDictionary<int, ulong> Hashes, int EndTick, LogEntry.Stopped? Stopped = null, LogEntry.Cleared? Cleared = null)
{
    const string ActionSuffix = ".action", TickSuffix = ".tick"; // after the line, in the Property of an error
    /// <summary>Reads the log; a bad line throws <see cref="InputFormatException"/> naming it (<c>run.jsonl[3].action</c>).</summary>
    public static RunRecord Read(IFileSystem fileSystem, string path)
    {
        var lines = fileSystem.File.ReadAllLines(path);
        string name = fileSystem.Path.GetFileName(path);
        LogEntry.Header? header = null;
        int? end = null;
        LogEntry.Stopped? stopped = null;
        LogEntry.Cleared? cleared = null;
        var inputs = new Dictionary<int, HeldStep>();
        var hashes = new Dictionary<int, ulong>();
        for (int index = 0; index < lines.Length; index++)
        {
            string property = $"{name}[{index}]";
            switch (Entry(lines[index], property))
            {
                case LogEntry.Header first when index == 0:
                    header = first;
                    break;
                case LogEntry.Pointer pointer:
                    var action = PlayScriptParser.ParseAction(pointer.Action, property + ActionSuffix);
                    // A tap is logged as the down and up it became.
                    if (action == ScriptAction.Tap) throw new InputFormatException(property + ActionSuffix, $"'{pointer.Action}' is not a pointer event");
                    var phase = PointerEvents.PhaseOf(action);
                    Add(inputs, pointer.Tick, new HeldStep(Pointer: new HeldPointer(phase, pointer.X, pointer.Y)), property + TickSuffix);
                    break;
                case LogEntry.Key key:
                    Add(inputs, key.Tick, new HeldStep(Key: PlayerInputParser.KeyOf(key.Pressed)), property + TickSuffix);
                    break;
                case LogEntry.Hash hash:
                    Add(hashes, hash.Tick, hash.State, property + TickSuffix);
                    break;
                case LogEntry.Stopped gate:
                    stopped = gate;
                    break;
                case LogEntry.Cleared won:
                    cleared = won;
                    break;
                case LogEntry.End last:
                    end = last.Tick;
                    break;
                default:
                    throw new InputFormatException(property, "a header is only the first line");
            }
        }
        if (header == null) throw new InputFormatException(name, "has no header");
        // A run cut off before its end (a crash) can still be replayed as far as its last hash.
        return new RunRecord(header, inputs, hashes, end ?? hashes.Keys.DefaultIfEmpty(0).Max(), stopped, cleared);
    }

    static LogEntry Entry(string line, string property)
    {
        try
        {
            return JsonSerializer.Deserialize<LogEntry>(line, RunLog.Json) ?? throw new InputFormatException(property, "is empty");
        }
        catch (JsonException error)
        {
            throw new InputFormatException(property, $"cannot be read: {error.Message}");
        }
        catch (System.NotSupportedException error) // a line with no "type"
        {
            throw new InputFormatException(property, $"cannot be read: {error.Message}");
        }
    }

    static void Add<T>(Dictionary<int, T> byTick, int tick, T value, string property)
    {
        if (!byTick.TryAdd(tick, value)) throw new InputFormatException(property, $"tick {tick} is given twice");
    }
}
