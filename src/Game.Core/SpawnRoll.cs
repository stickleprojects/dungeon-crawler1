using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;

namespace Game.Core;

/// <summary>Which of a map's monsters are there when a level starts.</summary>
public static class SpawnRoll
{
    /// <summary>Turns the world seed into the seed of a stream of its own, so the rolls here do not move the fight's. Changing it changes who turns up for every seed.</summary>
    const ulong StreamSalt = 0x5350_4157_4E52_4F4CUL;
    const int WholePercent = 100;

    /// <summary>
    /// Only the monsters allowed on <paramref name="difficulty"/> are there at all: the others draw no roll and are not counted as one of a kind.
    /// Each of the rest turns up with a chance of <paramref name="percent"/> in 100, and a map's only monster of a kind and one marked <see cref="EnemyPlacement.Always"/> always do.
    /// The same arguments give the same monsters; with one seed, those of a lower chance are among those of a higher. None is ever added.
    /// </summary>
    public static IReadOnlyList<EnemyPlacement> Choose(IReadOnlyList<EnemyPlacement> placed, int percent, Difficulty difficulty, ulong seed)
    {
        var rng = new Rng(seed ^ StreamSalt);
        var allowed = placed.Where(enemy => enemy.AllowedDifficulties.Includes(difficulty)).ToList();
        var alone = allowed.GroupBy(enemy => enemy.Kind).Where(kind => kind.Count() == 1).Select(kind => kind.Key).ToHashSet();
        var present = new List<EnemyPlacement>();
        foreach (var enemy in allowed)
        {
            // Drawn for every monster, one that is there anyway too, so that no monster's roll depends on what else the map holds before it.
            int roll = rng.NextInt(0, WholePercent);
            if (enemy.Always || alone.Contains(enemy.Kind) || roll < percent) present.Add(enemy);
        }
        return present;
    }
}
