using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Abstractions;
using System.Linq;
using Game.Client.Input;
using Game.Client;
using Playtest.Session;

namespace Playtest.Ai;

/// <summary>
/// A model as the player. Each turn it is sent the picture and a few lines of what it did before, nothing of the game's state, and
/// answers with one line of the protocol. It stops when it quits, at its turn or cost limit, or when the model gives nothing usable.
/// </summary>
public sealed class AiPlayer
{
    public const string QuitEnd = "the player quit", TurnEnd = "turn limit", CostEnd = "cost limit", ReplyEnd = "no usable reply", ModelEnd = "model failed", ClearedEnd = "level cleared";
    /// <summary>Asks for one turn before the run is given up: each costs money.</summary>
    public const int MaxAsksPerTurn = 3;
    /// <summary>Turns the player is reminded of. More makes every ask dearer.</summary>
    public const int MemoryTurns = 8;

    /// <summary>Ticks the AI holds beyond <see cref="PlayInput.HoldTicks"/>, so its release is an aimed cast and not a tap.</summary>
    const int HoldSpareTicks = 2;

    internal static readonly string Rules = $$"""
        You are playing a dungeon game, which you see only as pictures. Each message holds the screen as it is now,
        and after your first look also, before it, the screen as you last saw it, so you can see what changed. Tap places in the newest.
        You are the knight. Tap the floor to run there. Tap an enemy to attack it with the sword, or a chest to open it.
        One tap is enough: with the sword the knight goes to the enemy and keeps attacking until it dies, or goes and opens the chest. So after such a tap,
        wait. A tap that misses lands on the floor, and the knight leaves his fight to run there. A pale ring shows for a moment where he
        was told to run: if one appears when you meant to tap an enemy, you missed it. The view moves with the knight, so find things again
        in the newest picture.
        The buttons at the bottom choose the sword or the fireball, and light or put away your torch. There is a fireball button only once
        you have the fire staff, which you may have to find in a chest.
        Your health is at the top left. At the top right is the health of one enemy: one that is close to you with no wall between, or one you
        hurt in the last few seconds. It is the one hurt last, else the nearest. With no such enemy there is no bar.
        The enemies:
        BANSHEE: a pale white floating ghost.
        HOLLOW WARDEN: an empty suit of dull green armour with a huge blade. It is slow, and lifts the blade before it strikes.
        CINDER SHADE: a ghost of embers, dark red with a fiery glow below. It keeps its distance and throws fire; a ball grows in its
        hands first.
        EMBER WISP: a small glowing coal with a flame. It drifts up to you, swells and turns white, then bursts, burning everything near
        it, other enemies too. It bursts when killed, so kill it from afar.
        GNASHING COFFER: looks like a chest until it wakes, then shows teeth and eyes and hops after you. While it pretends, its lid
        lifts a little now and then.
        SLAG CRAWLER: a low, many-legged beast of dark rock with orange cracks, which brighten just before it bites. It lives in lava;
        badly hurt it goes back there to heal, so stand between it and the lava.
        Fight the enemies you can see, look for more, and open chests. Time stands still while you think.
        When your health is low, back off: tap the floor away from the enemies. Against an enemy at a distance, choose the fireball button and
        cast. Answer down on the enemy (or on the floor where the ball should land), then
        next turn wait {{PlayInput.HoldTicks + HoldSpareTicks}} ticks, then up at the same place; each cast throws one ball, after the knight stands still for a moment.
        Moving before then cancels it. It is slower than the sword, so choose the sword again for enemies beside you.
        A tap with the fireball chosen only walks, unless you have the instant cast, which you may find in a chest: the screen then says
        INSTANT CAST FOUND, and the fireball button shows a small bolt once you have the staff. With it, a tap on an enemy throws a weaker
        ball at once. Without it, a tap on an enemy that is over lava, where he cannot walk, casts at it. One tap throws one ball, so after it wait: he may first have to wait until he can cast again. Hold, aim and
        release as above is still the full cast, and a tap on the floor still walks.
        A ball aimed farther than he can throw falls short: he never walks nearer to cast, so walk closer yourself.
        Answer with one line of JSON and nothing else, one of:
        {"type":"tap","x":512,"y":352,"note":"..."}
        {"type":"down","x":512,"y":352,"note":"..."}
        {"type":"up","x":512,"y":352,"note":"..."}
        {"type":"wait","ticks":30,"note":"..."}
        {"type":"quit","note":"..."}
        x and y are pixels from the newest picture's top left corner. 30 ticks are one second; a wait ends early if you are hit or an enemy dies.
        The note is a few words on what you are doing and on anything that looks wrong to you.
        """;

    readonly IModel _model;
    readonly IFileSystem _fileSystem;
    readonly string _runPath;
    readonly double _maxCostUsd;
    readonly Queue<string> _memory = new();
    /// <summary>The screen at the turn before; null on the first turn.</summary>
    byte[]? _lastPicture;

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
        byte[][] pictures = _lastPicture == null ? [png] : [_lastPicture, png];
        _lastPicture = png;
        string? refused = null;
        for (int ask = 0; ask < MaxAsksPerTurn; ask++)
        {
            // Checked before asking, so a run goes over by one ask at most.
            if (Run.CostUsd() >= _maxCostUsd) return Stop(CostEnd);
            ModelReply answer;
            try
            {
                answer = _model.Ask(Rules, Question(reply, refused, pictures.Length), pictures);
            }
            catch (ModelException error)
            {
                return Stop($"{ModelEnd}: {error.Message}");
            }
            var (input, note, problem) = Understand(answer.Text, reply.Picture);
            refused = problem;
            Keep(new AiAsk(reply.Turn, answer.Text, note, answer.InputTokens, answer.OutputTokens, answer.CostUsd, problem, answer.ModelId));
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

    string Question(TurnReply reply, string? refused, int pictures)
    {
        string size = string.Create(CultureInfo.InvariantCulture, $"{reply.Picture.Width}x{reply.Picture.Height}");
        var lines = new List<string> { pictures == 1 ? $"The picture is {size}." : $"Two pictures, each {size}: first the screen at your last look, then the screen now." };
        lines.Add(_memory.Count == 0 ? "This is your first look." : "What you did before, oldest first:");
        lines.AddRange(_memory);
        if (refused != null) lines.Add($"Your last answer could not be used ({refused}). Answer with one line of JSON as described.");
        return string.Join('\n', lines);
    }

    void Remember(int turn, PlayerInput input, string? note)
    {
        string did = Describe(input);
        _memory.Enqueue(note == null ? $"turn {turn}: {did}" : $"turn {turn}: {did} ({note})");
        if (_memory.Count > MemoryTurns) _memory.Dequeue();
    }

    /// <summary>What the player is told it did.</summary>
    internal static string Describe(PlayerInput input) => input switch
    {
        PlayerInput.Pointer { Action: ScriptAction.Tap } tap => $"tapped {tap.X},{tap.Y}",
        PlayerInput.Pointer pointer => $"pointer {PlayScriptParser.WordOf(pointer.Action)} at {pointer.X},{pointer.Y}",
        PlayerInput.Wait wait => $"waited {wait.Ticks} ticks",
        PlayerInput.Key key => $"pressed {PlayerInputParser.WordOf(key.Pressed)}",
        PlayerInput.Quit => "quit",
        _ => throw new ArgumentOutOfRangeException(nameof(input), input, "no words for this input"),
    };

    /// <summary>Takes the outermost braces of the answer, so words or a code fence around the JSON do not spoil it.</summary>
    static (PlayerInput? Input, string? Note, string? Problem) Understand(string answer, Game.Client.Runs.HeldPicture picture)
    {
        if (!ModelAnswer.TryRead(answer, out var line, out string? note, out string? problem)) return (null, null, problem);
        try
        {
            return (PlayerInputParser.Parse(line.ToJsonString(), picture.Width, picture.Height), note, null);
        }
        catch (InputFormatException error)
        {
            return (null, null, $"{error.Property}: {error.Reason}");
        }
    }
}
