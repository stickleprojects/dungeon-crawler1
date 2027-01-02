using Game.Core.Entities;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Bots;

/// <summary>The chests, potions and monsters a bot has seen and not yet seen gone.</summary>
public sealed class Memory
{
    readonly SortedDictionary<EntityId, SeenChest> _chests = new();
    readonly List<Vec3> _potions = new();
    readonly SortedDictionary<EntityId, SeenMonster> _monsters = new();

    public IReadOnlyList<SeenChest> ShutChests => _chests.Values.Where(c => !c.Open).ToList();
    public IReadOnlyList<Vec3> Potions => _potions;

    public IReadOnlyList<SeenMonster> Monsters => _monsters.Values.ToList();

    public void Remember(Sighting seen)
    {
        foreach (var id in _chests.Where(c => ScreenView.Shows(seen.From, c.Value.Pos)).Select(c => c.Key).ToList()) _chests.Remove(id);
        foreach (var chest in seen.Chests) _chests[chest.Id] = chest;
        _potions.RemoveAll(p => ScreenView.Shows(seen.From, p));
        _potions.AddRange(seen.Potions);
        foreach (var id in _monsters.Where(m => ScreenView.Shows(seen.From, m.Value.Pos)).Select(m => m.Key).ToList()) _monsters.Remove(id);
        foreach (var monster in seen.Monsters) _monsters[monster.Id] = monster;
    }
}
