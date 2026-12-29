using System.Collections.Generic;
using System.Collections.Immutable;
using Game.Bots;
using Game.Core;

namespace BalanceCheck;

/// <summary>
/// Watches one game from outside and gathers the figures that say why it was won or lost. It reads the world, the events and the
/// commands, and changes none of them.
/// </summary>
public sealed class GameTelemetry
{
    readonly GameFigures _figures = new();
    readonly RoomLookup _rooms;
    readonly MonsterWakeTally _monsterWakes;
    readonly CombatTally _combat;
    readonly HeroItemTally _heroItems;
    readonly StuckTrail _stuckTrail;

    public GameTelemetry(IReadOnlyList<Room> rooms)
    {
        var ledger = new HitPointLedger();
        _rooms = new RoomLookup(rooms);
        _monsterWakes = new MonsterWakeTally(_figures, _rooms);
        _combat = new CombatTally(_figures, ledger, _rooms, _monsterWakes.StartRoomOf);
        _heroItems = new HeroItemTally(_figures, ledger);
        _stuckTrail = new StuckTrail(_figures, _rooms);
    }

    public ImmutableSortedDictionary<(string Section, string Measure), double> SortedFigures => _figures.SortedFigures;

    public void RecordCommand(World world, Command command, CommandResult result)
    {
        _figures.Increase(result.Accepted ? "commands sent, a game" : "commands refused, a game", command.GetType().Name);
        _combat.RecordCommand(command, result);
        _stuckTrail.RecordCommand(world.TickCount, command);
    }

    public void RecordTick(World world, IReadOnlyList<WorldEvent> events)
    {
        _figures.Increase("seconds in each room", _rooms.AreaLabelAt(world.Hero.Pos), 1.0 / GameConfig.TickRate);
        // Before the fight: a blow is filed by where its monster started.
        _monsterWakes.RecordTick(world);
        _combat.RecordTick(world, events);
        // After the fight: a potion is taken after every blow of its tick.
        _heroItems.RecordTick(world, events);
        _stuckTrail.RecordTick(world);
    }

    /// <summary>Call once, when the game is over.</summary>
    public void RecordOutcome(World world, GameResult result)
    {
        _figures.Increase("the game", "seconds", (double)result.Ticks / GameConfig.TickRate);
        _figures.Increase("the game", "hit points left", result.HeroHp);
        _combat.RecordOutcome(world);
        _monsterWakes.RecordOutcome(world, result);
        _heroItems.RecordOutcome(world);
        _stuckTrail.RecordOutcome(world, result);
    }
}
