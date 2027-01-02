using System.Collections.Generic;
using System.Linq;
using Game.Bots;
using Game.Core;
using Game.Core.Entities;

namespace BalanceCheck;

/// <summary>Counts which monsters of one game woke: how many at once, from which rooms, and who was awake when the hero died.</summary>
public sealed class MonsterWakeTally(GameFigures figures, RoomLookup rooms)
{
    readonly Dictionary<EntityId, string> _startRooms = new();
    HashSet<EntityId> _awakeLastTick = new();

    public string StartRoomOf(EntityId monsterId) => _startRooms[monsterId];

    /// <summary>Call after each tick, the first included: where monsters stand then is where they started.</summary>
    public void RecordTick(World world)
    {
        const string woken = "monsters awake";
        var enemies = world.Entities.Where(entity => entity.IsEnemy).ToList();
        foreach (var enemy in enemies)
            if (!_startRooms.ContainsKey(enemy.Id)) _startRooms[enemy.Id] = rooms.AreaLabelAt(enemy.Pos);
        // A disguised ambusher is idle until it wakes, and an idle one has not noticed him.
        var awake = enemies.Where(enemy => enemy.IsAlive && enemy.Brain!.State is not (BrainState.Idle or BrainState.Dead))
            .Select(enemy => enemy.Id).ToHashSet();
        int newlyAwake = awake.Count(id => !_awakeLastTick.Contains(id));
        _awakeLastTick = awake;
        figures.Increase(woken, "woken in the game", newlyAwake);
        figures.RaiseIfHigher(woken, "most woken in one tick", newlyAwake);
        figures.RaiseIfHigher(woken, "most awake at once", awake.Count);
        figures.RaiseIfHigher(woken, "most start rooms awake at once", awake.Select(id => _startRooms[id]).Distinct().Count());
    }

    public void RecordOutcome(World world, GameResult result)
    {
        if (result.End != GameEnd.Died) return;
        const string atDeath = "death: monsters awake, by kind", summary = "death: the crowd", place = "death: where he stood";
        figures.Increase(place, rooms.AreaLabelAt(world.Hero.Pos));
        foreach (var id in _awakeLastTick)
            figures.Increase(atDeath, TypeTables.Entity(world.Entities.First(entity => entity.Id == id).Kind).Name);
        figures.Increase(summary, "monsters awake", _awakeLastTick.Count);
        figures.Increase(summary, "start rooms they came from", _awakeLastTick.Select(id => _startRooms[id]).Distinct().Count());
    }
}
