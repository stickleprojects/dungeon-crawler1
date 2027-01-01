using Game.Core;
using Game.Core.Balancing;
using Game.Screenplay;

namespace Game.Bots;

/// <summary>
/// A bot's turn: it looks, takes its time to react, and sends what a player would. It needs <see cref="IGameView"/> and
/// <see cref="IGameCommands"/>, and remembers from tick to tick, so one serves one game.
/// </summary>
public sealed class PlayTick : ITask
{
    readonly BotBrain _brain;
    readonly ReactionDelay<Sighting> _reaction;
    readonly KnownMap _known;
    readonly RememberVisibleLand _rememberVisibleLand;
    readonly WhatIsOnScreen _whatIsOnScreen = new();
    readonly HeroSnapshot _heroSnapshot = new();

    /// <param name="width">Of the level's map, in tiles, as is <paramref name="depth"/>.</param>
    public PlayTick(BotSettings settings, Balance balance, ulong seed, int width, int depth)
    {
        _brain = new BotBrain(settings, balance, seed);
        _reaction = new ReactionDelay<Sighting>(settings.ReactionTicks);
        _known = new KnownMap(width, depth);
        _rememberVisibleLand = new RememberVisibleLand(_known);
    }

    /// <summary>The command the latest tick sent, or null if it sent none.</summary>
    public Command? LastCommand { get; private set; }

    /// <summary>For commands whose answer comes after the tick that sent them: the game refused this one.</summary>
    public void Refused(Command command, int tick) => _brain.Refused(command, tick);

    /// <summary>
    /// A tick on which the bot only looks, as while his finger is busy: <see cref="PerformAs"/> without the deciding. His reaction time
    /// is counted in ticks, so he must look on every one. Returns what has been seen long enough to act on, or null.
    /// </summary>
    public Sighting? ObserveTick(Actor actor)
    {
        actor.AttemptsTo(_rememberVisibleLand);
        return _reaction.TryPass(actor.AsksFor(_whatIsOnScreen), out var old) ? old : null;
    }

    public void PerformAs(Actor actor)
    {
        var seen = ObserveTick(actor);
        var self = actor.AsksFor(_heroSnapshot);
        LastCommand = _brain.Decide(self, seen, _known);
        if (LastCommand == null) return;
        var result = actor.Using<IGameCommands>().Submit(LastCommand);
        if (!result.Accepted) _brain.Refused(LastCommand, self.Tick);
    }
}
