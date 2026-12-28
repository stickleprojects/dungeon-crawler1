using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;

namespace Game.Bots;

/// <summary>
/// What a bot does with no one to fight: a potion it wants, then, if it hunts, the nearest monster it has seen, the nearest shut chest,
/// and else a look at what it has not seen.
/// </summary>
internal sealed class Errands(BotSettings settings, Memory memory, LetBe letBe)
{
    const int WholePercent = 100;

    Command? _lastWalk;

    public Command? Decide(Self self, KnownMap map)
    {
        if (self.Hp * WholePercent < self.MaxHp * settings.FetchesPotionsBelowPercent)
        {
            var potion = ByWalk(self, map, memory.Potions, p => p).Select(p => (Vec3?)p).FirstOrDefault();
            if (potion is Vec3 at) return Walk(self, at, map);
        }

        if (settings.HuntsAllItSees)
        {
            var monster = ByWalk(self, map, memory.Monsters.Where(m => !letBe.Holds(m.Id, self.Tick)), m => m.Pos).FirstOrDefault();
            // The middle of its tile: a tap that moved with every step it takes would have him plan his walk again each tick.
            if (monster != null) return Walk(self, CentreOf(monster.Pos), map);
        }

        var chest = ByWalk(self, map, memory.ShutChests.Where(c => !letBe.Holds(c.Id, self.Tick)), c => c.Pos).FirstOrDefault();
        if (chest != null)
        {
            if (!ScreenView.Shows(self.Pos, chest.Pos)) return Walk(self, chest.Pos, map);
            return self.Order == CommandOrder.OpenChest && self.OrderTargetId == chest.Id ? null : new OpenChest(chest.Id);
        }

        if (self.Order == CommandOrder.Move) return null;
        return Footwork.Frontier(map, self.Pos) is Vec3 edge ? Walk(self, edge, map) : null;
    }

    /// <summary>Those a known walk leads to, the nearest first.</summary>
    static IEnumerable<T> ByWalk<T>(Self self, KnownMap map, IEnumerable<T> things, Func<T, Vec3> at) =>
        things.Select(thing => (Thing: thing, Length: Footwork.WalkLength(map, self.Pos, at(thing))))
            .Where(found => found.Length.HasValue).OrderBy(found => found.Length).Select(found => found.Thing);

    static Vec3 CentreOf(Vec3 point) => new(point.TileX + TileMap.TileCentre, 0f, point.TileZ + TileMap.TileCentre);

    /// <summary>Taps towards a place, once: the same tap again while he is still walking would only make him plan again.</summary>
    Command? Walk(Self self, Vec3 to, KnownMap map)
    {
        if (Footwork.TapToward(map, self.Pos, to) is not Vec3 tap) return null;
        var command = new MoveTo(tap);
        if (self.Order == CommandOrder.Move && command.Equals(_lastWalk)) return null;
        return _lastWalk = command;
    }
}
