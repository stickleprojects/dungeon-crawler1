using System.Collections.Generic;
using System.Linq;
using Game.Bots;
using Game.Client.Runs;
using Game.Core;
using Game.Screenplay;

namespace Playtest.Journey;

/// <summary>
/// Plays the running level with a bot, by touch, until it is won, the hero dies or the ticks run out. The actor needs
/// <see cref="DesktopGame"/>, <see cref="FingerDriver"/> and a view of the level (<see cref="IGameView"/>). It serves one level.
/// </summary>
public sealed class PlayLevelWithBot(BotSettings settings, int maxTicks) : ITask
{
    readonly List<string> _unintendedTouches = new();
    readonly List<PointerOutcome> _gestureAnswers = new();

    /// <summary>The gestures that did something other than the bot meant, each with its tick.</summary>
    public IReadOnlyList<string> UnintendedTouches => _unintendedTouches;

    public void PerformAs(Actor actor)
    {
        var game = actor.Using<DesktopGame>();
        var finger = actor.Using<FingerDriver>();
        var world = game.View.World;
        var playTick = new PlayTick(settings, world.Balance, world.Seed, world.Map.Width, world.Map.Depth);
        // While the finger is busy the bot looks but does not decide: he could not act on it.
        while (world.Outcome == WorldOutcome.Playing && world.TickCount < maxTicks)
        {
            if (finger.IsGesturing) playTick.ObserveTick(actor);
            else actor.AttemptsTo(playTick);
            var pointer = finger.TakePointerEvent();
            game.StepFrame(pointer);
            if (!pointer.HasValue) continue;
            _gestureAnswers.AddRange(game.View.PointerOutcomes);
            if (finger.IsGesturing) continue;
            RecordUnintendedTouch(finger.CurrentCommand!, world.TickCount);
            ReportRefusedCommandsToBot(playTick, world.TickCount);
            _gestureAnswers.Clear();
        }
    }

    void RecordUnintendedTouch(Command meant, int tick)
    {
        string? difference = TouchCheck.Difference(meant, _gestureAnswers);
        if (difference != null) _unintendedTouches.Add($"tick {tick}: {difference}");
    }

    void ReportRefusedCommandsToBot(PlayTick playTick, int tick)
    {
        foreach (var refused in _gestureAnswers.Where(answer => !answer.Result.Accepted)) playTick.Refused(refused.Command, tick);
    }
}
