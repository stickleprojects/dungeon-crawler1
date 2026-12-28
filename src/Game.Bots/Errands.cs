using System.Linq;
using Game.Core;
using Game.Core.Entities;

namespace Game.Bots;

/// <summary>What a bot does with no one to fight: a potion when low, the nearest shut chest, and else a look at what it has not seen.</summary>
internal sealed class Errands(BotSettings settings, Memory memory, LetBe letBe)
{
    /// <summary>"Low": under this share of full health. The agent's number.</summary>
    const int LowHealthPercent = 50;
    const int WholePercent = 100;

    Command? _lastWalk;

    public Command? Decide(Self self, KnownMap map)
    {
        if (settings.FetchesPotions && self.Hp * WholePercent < self.MaxHp * LowHealthPercent)
        {
            var potion = memory.Potions.Where(p => Footwork.WalkLength(map, self.Pos, p) is not null)
                .OrderBy(p => Footwork.WalkLength(map, self.Pos, p)).Select(p => (Vec3?)p).FirstOrDefault();
            if (potion is Vec3 at) return Walk(self, at, map);
        }

        var chest = memory.ShutChests
            .Where(c => !letBe.Holds(c.Id, self.Tick) && Footwork.WalkLength(map, self.Pos, c.Pos) is not null)
            .OrderBy(c => Footwork.WalkLength(map, self.Pos, c.Pos)).FirstOrDefault();
        if (chest != null)
        {
            if (!ScreenView.Shows(self.Pos, chest.Pos)) return Walk(self, chest.Pos, map);
            return self.Order == CommandOrder.OpenChest && self.OrderTargetId == chest.Id ? null : new OpenChest(chest.Id);
        }

        if (self.Order == CommandOrder.Move) return null;
        return Footwork.Frontier(map, self.Pos) is Vec3 edge ? Walk(self, edge, map) : null;
    }

    /// <summary>Taps towards a place, once: the same tap again while he is still walking would only make him plan again.</summary>
    Command? Walk(Self self, Vec3 to, KnownMap map)
    {
        if (Footwork.TapToward(map, self.Pos, to) is not Vec3 tap) return null;
        var command = new MoveTo(tap);
        if (self.Order == CommandOrder.Move && command.Equals(_lastWalk)) return null;
        return _lastWalk = command;
    }
}
