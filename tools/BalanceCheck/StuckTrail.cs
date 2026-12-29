using System.Collections.Generic;
using System.Linq;
using Game.Bots;
using Game.Core;

namespace BalanceCheck;

/// <summary>Keeps what the hero of one game did of late, and counts it when the game times out, to show what he was stuck at.</summary>
public sealed class StuckTrail(GameFigures figures, RoomLookup rooms)
{
    /// <summary>How far back his commands and places are kept (30 s).</summary>
    const int TimeoutHistoryTicks = 30 * GameConfig.TickRate;

    readonly Queue<(int Tick, string Kind)> _recentCommands = new();
    readonly Queue<(int X, int Z)> _heroTrail = new();

    public void RecordCommand(int tick, Command command) => _recentCommands.Enqueue((tick, command.GetType().Name));

    public void RecordTick(World world)
    {
        _heroTrail.Enqueue((world.Hero.Pos.TileX, world.Hero.Pos.TileZ));
        if (_heroTrail.Count > TimeoutHistoryTicks) _heroTrail.Dequeue();
        while (_recentCommands.Count > 0 && world.TickCount - _recentCommands.Peek().Tick > TimeoutHistoryTicks) _recentCommands.Dequeue();
    }

    public void RecordOutcome(World world, GameResult result)
    {
        if (result.End != GameEnd.TimedOut) return;
        const string stuck = "time out: the last 30 s";
        figures.Increase("time out: where he stood", rooms.AreaLabelAt(world.Hero.Pos));
        figures.Increase(stuck, "different tiles stood on", _heroTrail.Distinct().Count());
        figures.Increase(stuck, "monsters left alive", world.Entities.Count(entity => entity.IsEnemy && entity.IsAlive));
        foreach (var (_, kind) in _recentCommands) figures.Increase(stuck, $"commands: {kind}");
    }
}
