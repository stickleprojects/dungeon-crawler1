using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Game.Client;

namespace Playtest.Ai;

/// <summary>
/// A model as the player. Each turn it is sent the picture and a few lines of what it did before, nothing of the game's state, and
/// answers with one line of the protocol. It stops when it quits, at its turn or cost limit, or when the model gives nothing usable.
/// </summary>
public sealed class AiPlayer
{
    public const string QuitEnd = "the player quit", TurnEnd = "turn limit", CostEnd = "cost limit", ReplyEnd = "no usable reply", ModelEnd = "model failed";
    /// <summary>Asks for one turn before the run is given up: each costs money.</summary>
    public const int MaxAsksPerTurn = 3;
    /// <summary>Turns the player is reminded of. More makes every ask dearer.</summary>
    public const int MemoryTurns = 8;
    const int NoteChars = 200;
    const string NoteField = "note";

    internal const string Rules = """
        You are playing a dungeon game, which you see only as pictures. Each message holds the screen as it is now.
        You are the knight. Tap the floor to run there. Tap an enemy to attack it, or a chest to open it.
        The buttons at the bottom choose the sword or the fireball, and light or put away your torch.
        Your health is at the top left; the enemy you are fighting is at the top right.
        Fight the enemies you can see, look for more, and open chests. Time stands still while you think.
        Answer with one line of JSON and nothing else, one of:
        {"type":"tap","x":512,"y":352,"note":"..."}
        {"type":"wait","ticks":30,"note":"..."}
        {"type":"quit","note":"..."}
        x and y are pixels from the picture's top left corner. 30 ticks are one second; a wait ends early if you are hit or an enemy dies.
        The note is a few words on what you are doing and on anything that looks wrong to you.
        """;

    readonly IModel _model;
    readonly IFileSystem _fileSystem;
    readonly string _runPath;
    readonly double _maxCostUsd;
    readonly Queue<string> _memory = new();

    /// <param name="runPath">Where ai.json is written, after every ask.</param>
    public AiPlayer(IModel model, string modelName, IFileSystem fileSystem, string runPath, double maxCostUsd)
    {
        _model = model;
        _fileSystem = fileSystem;
        _runPath = runPath;
        _maxCostUsd = maxCostUsd;
        Run = new AiRun(modelName, []);
    }

    public AiRun Run { get; private set; }

    /// <summary>Whether the player stopped because it could not be made to play.</summary>
    public bool Failed => Run.Ended != null && (Run.Ended.StartsWith(ReplyEnd, StringComparison.Ordinal) || Run.Ended.StartsWith(ModelEnd, StringComparison.Ordinal));

    /// <returns>Null when the player has stopped; <see cref="AiRun.Ended"/> says why.</returns>
    public PlayerInput? Next(TurnReply reply)
    {
        byte[] png = _fileSystem.File.ReadAllBytes(reply.PicturePath);
        string? refused = null;
        for (int ask = 0; ask < MaxAsksPerTurn; ask++)
        {
            // Checked before asking, so a run goes over by one ask at most.
            if (Run.CostUsd() >= _maxCostUsd) return Stop(CostEnd);
            ModelReply answer;
            try
            {
                answer = _model.Ask(Rules, Question(reply, refused), png);
            }
            catch (ModelException error)
            {
                return Stop($"{ModelEnd}: {error.Message}");
            }
            var (input, note, problem) = Understand(answer.Text, reply.Picture);
            refused = problem;
            Keep(new AiAsk(reply.Turn, answer.Text, note, answer.InputTokens, answer.OutputTokens, answer.CostUsd, problem));
            if (input == null) continue;
            Remember(reply.Turn, input, note);
            if (input is PlayerInput.Quit) return Stop(QuitEnd);
            return input;
        }
        return Stop($"{ReplyEnd}: {refused}");
    }

    /// <summary>Records why the run ended, if the player had not already stopped.</summary>
    public void End(string why)
    {
        if (Run.Ended == null) Stop(why);
    }

    PlayerInput? Stop(string why)
    {
        Run = Run with { Ended = why };
        Run.Write(_fileSystem, _runPath);
        return null;
    }

    void Keep(AiAsk ask)
    {
        Run = Run with { Asks = [.. Run.Asks, ask] };
        Run.Write(_fileSystem, _runPath);
    }

    string Question(TurnReply reply, string? refused)
    {
        var lines = new List<string> { string.Create(CultureInfo.InvariantCulture, $"The picture is {reply.Picture.Width}x{reply.Picture.Height}.") };
        lines.Add(_memory.Count == 0 ? "This is your first look." : "What you did before, oldest first:");
        lines.AddRange(_memory);
        if (refused != null) lines.Add($"Your last answer could not be used ({refused}). Answer with one line of JSON as described.");
        return string.Join('\n', lines);
    }

    void Remember(int turn, PlayerInput input, string? note)
    {
        string did = input switch
        {
            PlayerInput.Pointer pointer => $"tapped {pointer.X},{pointer.Y}",
            PlayerInput.Wait wait => $"waited {wait.Ticks} ticks",
            PlayerInput.Key key => $"pressed {PlayerInputParser.WordOf(key.Pressed)}",
            _ => "quit",
        };
        _memory.Enqueue(note == null ? $"turn {turn}: {did}" : $"turn {turn}: {did} ({note})");
        if (_memory.Count > MemoryTurns) _memory.Dequeue();
    }

    /// <summary>Takes the outermost braces of the answer, so words or a code fence around the JSON do not spoil it.</summary>
    static (PlayerInput? Input, string? Note, string? Problem) Understand(string answer, Game.Client.Runs.HeldPicture picture)
    {
        int from = answer.IndexOf('{'), to = answer.LastIndexOf('}');
        if (from < 0 || to < from) return (null, null, "no JSON in it");
        JsonObject? line;
        try
        {
            line = JsonNode.Parse(answer[from..(to + 1)]) as JsonObject;
            string? note = Note(line!);
            line!.Remove(NoteField);
            return (PlayerInputParser.Parse(line.ToJsonString(), picture.Width, picture.Height), note, null);
        }
        catch (JsonException)
        {
            return (null, null, "not one JSON object");
        }
        catch (ArgumentException) // a name given twice, found when the object is first read
        {
            return (null, null, "a field is given twice");
        }
        catch (InputFormatException error)
        {
            return (null, null, $"{error.Property}: {error.Reason}");
        }
    }

    static string? Note(JsonObject line)
    {
        if (line[NoteField] is not JsonValue value || !value.TryGetValue(out string? text)) return null;
        string flat = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return flat.Length <= NoteChars ? flat : flat[..NoteChars];
    }
}
