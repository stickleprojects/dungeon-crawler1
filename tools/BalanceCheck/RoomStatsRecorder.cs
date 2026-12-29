using System;
using System.Collections.Generic;
using System.Linq;
using Game.Bots;
using Game.Core;
using Game.Core.Entities;

namespace BalanceCheck;

/// <summary>Watches one game from outside, a tick at a time, and tallies it by room. It reads the world and the events, and changes neither.</summary>
public sealed class RoomStatsRecorder(IReadOnlyList<Room> rooms)
{
    readonly RoomTally[] _roomTallies = Enumerable.Range(0, rooms.Count + 1).Select(_ => new RoomTally()).ToArray();
    readonly Dictionary<int, int> _hitPointsLeftByCreature = new();

    public void RecordTick(World world, IReadOnlyList<WorldEvent> events)
    {
        var hero = world.Hero;
        int at = RoomTallyIndexAt(hero.Pos);
        var tally = _roomTallies[at] with { TicksSpent = _roomTallies[at].TicksSpent + 1 };
        // A tick's sword blow is reported before its balls land, so the latest of the two says what did the damage.
        bool fireball = false;
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case EventKind.MeleeSwing: fireball = false; break;
                case EventKind.FireballLanded: fireball = happened.EntityId == hero.Id; break;
                case EventKind.PickupTaken:
                    _hitPointsLeftByCreature[hero.Id] = _hitPointsLeftByCreature.GetValueOrDefault(hero.Id, hero.MaxHp) + happened.Amount;
                    break;
                case EventKind.CastStarted when happened.OtherId < 0:
                    var aim = world.HeroControl.CastPoint;
                    if (aim != null && !world.Map.LineClear(hero.Pos.X, hero.Pos.Z, aim.Value.X, aim.Value.Z))
                        tally = tally with { FireballsLobbedOverWall = tally.FireballsLobbedOverWall + 1 };
                    break;
                case EventKind.EntityDamaged:
                    var victim = world.Entities.First(entity => entity.Id == happened.EntityId);
                    int before = _hitPointsLeftByCreature.GetValueOrDefault(victim.Id, victim.MaxHp);
                    int lost = Math.Min(before, happened.Amount);
                    _hitPointsLeftByCreature[victim.Id] = before - lost;
                    if (victim.Id == hero.Id)
                    {
                        var monster = world.Entities.First(entity => entity.Id == happened.OtherId).Kind;
                        tally = tally with { HitPointsLostByMonster = tally.HitPointsLostByMonster.SetItem(monster, tally.HitPointsLostByMonster.GetValueOrDefault(monster) + lost) };
                        if (lost > 0 && before == lost)
                            tally = tally with { HeroDeathsByMonster = tally.HeroDeathsByMonster.SetItem(monster, tally.HeroDeathsByMonster.GetValueOrDefault(monster) + 1) };
                    }
                    else if (happened.OtherId == hero.Id)
                        tally = fireball
                            ? tally with { HitPointsTakenByFireballs = tally.HitPointsTakenByFireballs + lost }
                            : tally with { HitPointsTakenBySword = tally.HitPointsTakenBySword + lost };
                    break;
            }
        _roomTallies[at] = tally;
    }

    /// <summary>Call once, when the game is over: a time-out counts in the room the hero is left in.</summary>
    public SimulatedGameResult CountEndInLastRoom(World world, GameResult result)
    {
        if (result.End == GameEnd.TimedOut)
        {
            int at = RoomTallyIndexAt(world.Hero.Pos);
            _roomTallies[at] = _roomTallies[at] with { TimeoutsWithHero = _roomTallies[at].TimeoutsWithHero + 1 };
        }
        return new SimulatedGameResult(result, _roomTallies.ToArray());
    }

    int RoomTallyIndexAt(Vec3 hero)
    {
        for (int i = 0; i < rooms.Count; i++)
            if (rooms[i].FloorTiles.Contains(hero.TileX, hero.TileZ)) return i;
        return rooms.Count;
    }
}
