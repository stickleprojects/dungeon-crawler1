using System.Collections.Generic;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Screenplay;
using Xunit;

namespace Game.Bots.Tests;

/// <summary>The turn is played against a view and commands that are no world, as a later one against the desktop app will be.</summary>
public class PlayTickTests
{
    const int Side = 21;
    static readonly EntityId BansheeId = EntityId.From(1);
    static readonly Vec3 Hero = Arena.At(10, 10);
    static readonly BotSettings SwordAtOnce = BotSettings.For(BotKind.SwordOnly) with { ReactionTicks = 0 };

    sealed class FakeGameView : IGameView
    {
        public Self Hero { get; set; } = new(1000, PlayTickTests.Hero, 30, 30, WeaponKind.Melee, false, false,
            CommandOrder.None, null, 0, false);

        public Sighting VisibleObjects { get; set; } = Sighting.Nothing(PlayTickTests.Hero) with
        {
            Monsters = [new(BansheeId, EntityKind.Banshee, Arena.At(11, 10), 0f, false, false)],
        };

        Self IGameView.OwnHero() => Hero;

        Sighting IGameView.VisibleObjects() => VisibleObjects;

        public void RememberVisibleLand(KnownMap land)
        {
            var room = Arena.Open(Side, Side);
            land.Look(room, room, Hero.Pos);
        }
    }

    sealed class RecordingGameCommands : IGameCommands
    {
        public List<Command> ReceivedCommands { get; } = [];
        public bool IsRefusing { get; set; }

        public CommandResult Submit(Command command)
        {
            ReceivedCommands.Add(command);
            return IsRefusing ? CommandResult.Reject("no") : CommandResult.Ok;
        }
    }

    readonly FakeGameView _view = new();
    readonly RecordingGameCommands _commands = new();

    Command? Turn(PlayTick turn)
    {
        var actor = new Actor();
        actor.Can(_view);
        actor.Can(_commands);
        actor.AttemptsTo(turn);
        return turn.LastCommand;
    }

    static PlayTick NewTurn(BotSettings settings) => new(settings, Arena.Balance, seed: 1, Side, Side);

    // Breaks if the turn sends anything but through the ability, or does not say what it sent.
    [Fact]
    public void What_is_seen_is_answered_through_the_command_ability()
    {
        var sent = Turn(NewTurn(SwordAtOnce));

        Assert.Equal(new Attack(BansheeId), sent);
        Assert.Equal([sent!], _commands.ReceivedCommands);
    }

    // Breaks if the turn acts on what is on screen before the reaction time has passed.
    [Fact]
    public void Nothing_is_sent_before_the_reaction_time()
    {
        var turn = NewTurn(SwordAtOnce with { ReactionTicks = 1 });

        Assert.Null(Turn(turn));
        Assert.NotNull(Turn(turn));
    }

    // Breaks if an earlier tick's command is still reported when this one sends none.
    [Fact]
    public void A_tick_that_sends_nothing_reports_nothing()
    {
        var turn = NewTurn(SwordAtOnce);
        Turn(turn);
        _view.Hero = _view.Hero with { Casting = true };

        Assert.Null(Turn(turn));
        Assert.Single(_commands.ReceivedCommands);
    }

    // Breaks if a refusal is not told to the brain, so that the bot keeps asking for what the game will not give.
    [Fact]
    public void A_refused_target_is_let_be()
    {
        var turn = NewTurn(SwordAtOnce);
        _commands.IsRefusing = true;
        var refused = Turn(turn);

        Assert.NotEqual(refused, Turn(turn));
    }

    // Breaks if a refusal that arrives after its tick, as a touched command's does, is forgotten.
    [Fact]
    public void A_target_refused_after_the_tick_is_let_be()
    {
        var turn = NewTurn(SwordAtOnce);
        var sent = Turn(turn);
        turn.Refused(sent!, _view.Hero.Tick);

        Assert.NotEqual(sent, Turn(turn));
    }

    // Breaks if the ticks a bot only watches do not count towards his reaction time, or if watching sends a command.
    [Fact]
    public void A_tick_only_watched_counts_towards_the_reaction_time()
    {
        var turn = NewTurn(SwordAtOnce with { ReactionTicks = 1 });
        var actor = new Actor();
        actor.Can(_view);

        turn.ObserveTick(actor);

        Assert.Empty(_commands.ReceivedCommands);
        Assert.NotNull(Turn(turn));
    }
}
