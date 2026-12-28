using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Bots;

/// <summary>The chests and potions a bot has seen and not yet seen gone.</summary>
public sealed class Memory
{
    readonly SortedDictionary<int, SeenChest> _chests = new();
    readonly List<Vec3> _potions = new();

    public IReadOnlyList<SeenChest> ShutChests => _chests.Values.Where(c => !c.Open).ToList();
    public IReadOnlyList<Vec3> Potions => _potions;

    public void Remember(Sighting seen)
    {
        foreach (var id in _chests.Where(c => ScreenView.Shows(seen.From, c.Value.Pos)).Select(c => c.Key).ToList()) _chests.Remove(id);
        foreach (var chest in seen.Chests) _chests[chest.Id] = chest;
        _potions.RemoveAll(p => ScreenView.Shows(seen.From, p));
        _potions.AddRange(seen.Potions);
    }
}
