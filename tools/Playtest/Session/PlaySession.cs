using System;
using System.Linq;
using Game.Client.Input;
using Game.Client.Runs;
using Game.Core;
using Game.Core.Entities;
using Playtest.Recording;
using Playtest.Gates;

namespace Playtest.Session;

/// <summary>What the player is given after a turn: the picture and, when the run is over, why: a failed gate or a cleared level. No other game state.</summary>
public sealed record TurnReply(int Turn, int Tick, string PicturePath, HeldPicture Picture, GateFailure? Failure, bool LevelCleared = false);

/// <summary>
/// Plays one run: takes an input, moves the held game on, logs what was done with its tick and the state hashes, asks the referee
/// and hands back the next picture. After a failed gate, a cleared level or <see cref="End"/> it takes no more.
/// </summary>
public sealed class PlaySession
{
    readonly IHeldGame _game;
    readonly RunLog _log;
    readonly Referee _referee;
    readonly RunFolder _folder;
    readonly int _delayTicks;
    readonly int _hashIntervalTicks;
    readonly float _density;
    int _turns;
    bool _ended;

    /// <param name="delayTicks">Ticks between a picture and the input that answers it taking effect.</param>
    public PlaySession(IHeldGame game, RunLog log, Referee referee, RunFolder folder, int delayTicks, int hashIntervalTicks)
    {
        _game = game;
        _log = log;
        _referee = referee;
        _folder = folder;
        _delayTicks = delayTicks;
        _hashIntervalTicks = hashIntervalTicks;
        _density = game.Identity.Density;
    }

    /// <summary>The first picture, of tick 0.</summary>
    public TurnReply Start()
    {
        _log.Write(new LogEntry.Header(_game.Identity, _delayTicks, _hashIntervalTicks, _game.RanOn));
        LogHash(_game.Facts);
        return Picture(input: null, atPress: null);
    }

    public TurnReply Play(PlayerInput input)
    {
        if (_ended) throw new InvalidOperationException("the run is over");
        HeldFacts? atPress = null;
        switch (input)
        {
            case PlayerInput.Wait wait:
                Wait(wait.Ticks);
                break;
            case PlayerInput.Key key:
                Delay();
                Advance(new HeldStep(Key: key.Pressed), new LogEntry.Key(_game.Facts.Tick, PlayerInputParser.WordOf(key.Pressed)));
                break;
            case PlayerInput.Pointer pointer:
                Delay();
                atPress = _game.Facts;
                if (pointer.Action == ScriptAction.Tap)
                {
                    Point(ScriptAction.Down, pointer);
                    Point(ScriptAction.Up, pointer);
                }
                else Point(pointer.Action, pointer);
                break;
            default:
                throw new InvalidOperationException($"{input.GetType().Name} is not a turn");
        }
        return Picture(input, atPress);
    }

    /// <summary>Closes the log with the last tick and its hash. Safe to call more than once.</summary>
    public void End()
    {
        if (_ended) return;
        _ended = true;
        var facts = _game.Facts;
        if (facts.Tick % _hashIntervalTicks != 0) _log.Write(new LogEntry.Hash(facts.Tick, facts.StateHash));
        _log.Write(new LogEntry.End(facts.Tick));
    }

    void Point(ScriptAction action, PlayerInput.Pointer at) =>
        Advance(new HeldStep(Pointer: new HeldPointer(PointerEvents.PhaseOf(action), at.X, at.Y)), new LogEntry.Pointer(_game.Facts.Tick, PlayScriptParser.WordOf(action), at.X, at.Y));

    void Delay()
    {
        for (int tick = 0; tick < _delayTicks; tick++) Advance(new HeldStep());
    }

    /// <summary>Up to <paramref name="ticks"/> ticks, ending early when the hero is hit, an enemy dies or the level is cleared.</summary>
    void Wait(int ticks)
    {
        var start = _game.Facts;
        for (int tick = 0; tick < ticks; tick++)
        {
            Advance(new HeldStep());
            var now = _game.Facts;
            if (Cleared || now.HeroHp < start.HeroHp || LivingEnemies(now) < LivingEnemies(start)) return;
        }
    }

    static int LivingEnemies(HeldFacts facts) => facts.Things.Count(thing => TypeTables.IsEnemy(thing.Kind) && thing.Alive);

    bool Cleared => _game.Facts.Outcome == WorldOutcome.LevelCleared;

    /// <summary>One tick, unless the level is cleared: what is left of the turn is dropped, as its input could restart the game.</summary>
    void Advance(HeldStep step, LogEntry? entry = null)
    {
        if (Cleared) return;
        if (entry != null) _log.Write(entry);
        _game.Frame(step with { Advance = true });
        var facts = _game.Facts;
        if (facts.Tick % _hashIntervalTicks == 0) LogHash(facts);
    }

    void LogHash(HeldFacts facts) => _log.Write(new LogEntry.Hash(facts.Tick, facts.StateHash));

    TurnReply Picture(PlayerInput? input, HeldFacts? atPress)
    {
        int turn = _turns++;
        string path = _folder.PicturePath(turn);
        _game.Frame(new HeldStep(PicturePath: path));
        var facts = _game.Facts;
        var picture = _game.Picture; // taken now: looking for the enemies draws more frames
        var failure = _referee.Check(new Turn(input, atPress, facts, picture, Sightings.Take(_game, _density)));
        bool cleared = Cleared;
        if (failure != null) _log.Write(new LogEntry.Stopped(facts.Tick, failure.Gate, failure.Detail));
        if (cleared) _log.Write(new LogEntry.Cleared(facts.Tick));
        if (failure != null || cleared) End();
        return new TurnReply(turn, facts.Tick, path, picture, failure, cleared);
    }
}
