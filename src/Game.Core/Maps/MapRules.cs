using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core.Maps;

/// <summary>A map has exactly one hero start. With none the world cannot be made (<see cref="LoadedMap.ToSetup"/>); with several only the first is used.</summary>
public sealed class HeroStartRule : IMapRule
{
    public const string Name = "hero-start";

    public IEnumerable<MapFinding> Check(LoadedMap map)
    {
        var starts = map.Objects.Select((placed, index) => (placed, index)).Where(o => o.placed.Type == MapObjectTypes.HeroStart).ToList();
        if (starts.Count == 0)
            yield return new MapFinding(Name, "objects", $"map has no {MapObjectTypes.HeroStart} object");
        foreach (var (placed, index) in starts.Skip(1))
            yield return new MapFinding(Name, $"objects[{index}]", $"extra {MapObjectTypes.HeroStart}: only the first is used", TileArea.Around(new[] { placed.Pos }));
    }
}

/// <summary>Warns of more enemies than have been measured (<see cref="MapLimits.MaxMeasuredEnemies"/>). Counts the whole map.</summary>
public sealed class EnemyCountRule : IMapRule
{
    public const string Name = "enemy-count";

    public IEnumerable<MapFinding> Check(LoadedMap map)
    {
        var enemies = map.Objects.Where(o => o.Type == MapObjectTypes.Banshee).Select(o => o.Pos).ToList();
        if (enemies.Count > MapLimits.MaxMeasuredEnemies)
            yield return new MapFinding(Name, "objects",
                $"{enemies.Count} enemies; more than {MapLimits.MaxMeasuredEnemies} has not been measured (a warning threshold, not a limit: {MapLimits.MaxMeasuredEnemies} enemies with {MapLimits.LightSlots} lights ran at 60 fps on the phone)",
                TileArea.Around(enemies));
    }
}

/// <summary>
/// Warns of more torches on one screen than can be lit (<see cref="MapLimits.MaxTorchesPerScreen"/>). The screen is a rectangle of floor
/// turned 45 degrees to the tiles (the view is isometric); it is tried at every place where its edges meet torches, and the fullest is reported.
/// </summary>
public sealed class TorchDensityRule : IMapRule
{
    public const string Name = "torches-per-screen";

    /// <summary>1 / sqrt 2: the 45 degree turn from map x and z to across and up the screen.</summary>
    const float Turn = 0.70710678f;

    readonly record struct Placed(float Across, float Deep, Vec3 Pos);

    public IEnumerable<MapFinding> Check(LoadedMap map)
    {
        var fullest = Fullest(map.Objects.Where(o => o.Type == MapObjectTypes.Torch).Select(o => Turned(o.Pos)).OrderBy(p => p.Across).ToList());
        if (fullest.Count > MapLimits.MaxTorchesPerScreen)
            yield return new MapFinding(Name, "objects",
                $"{fullest.Count} torches within one screen; only {MapLimits.MaxTorchesPerScreen} are sure of a light, so some may stay dark",
                TileArea.Around(fullest));
    }

    static Placed Turned(Vec3 pos) => new((pos.X - pos.Z) * Turn, (pos.X + pos.Z) * Turn, pos);

    /// <param name="torches">In order across the screen.</param>
    static IReadOnlyList<Vec3> Fullest(IReadOnlyList<Placed> torches)
    {
        IReadOnlyList<Vec3> best = Array.Empty<Vec3>();
        int end = 0;
        for (int left = 0; left < torches.Count; left++)
        {
            while (end < torches.Count && torches[end].Across - torches[left].Across <= MapLimits.ScreenAcrossUnits) end++;
            if (end - left <= best.Count) continue;   // too few in this strip to beat the best
            var strip = torches.Skip(left).Take(end - left).OrderBy(p => p.Deep).ToList();
            int low = 0;
            for (int high = 0; high < strip.Count; high++)
            {
                while (strip[high].Deep - strip[low].Deep > MapLimits.ScreenDeepUnits) low++;
                if (high - low + 1 > best.Count) best = strip.Skip(low).Take(high - low + 1).Select(p => p.Pos).ToList();
            }
        }
        return best;
    }
}
