using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Maps;
using Game.Core.Movement;

namespace Game.Bots;

/// <summary>Where the hero can get to by a tap or two: short steps, and the way to places farther off.</summary>
internal static class Footwork
{
    const float Diagonal = 0.70710678f;
    /// <summary>How long a step out of the way may be, in units.</summary>
    static readonly float[] StepUnits = [1.5f, 2.5f];
    static readonly (float X, float Z)[] Ways =
        [(1f, 0f), (Diagonal, Diagonal), (0f, 1f), (-Diagonal, Diagonal), (-1f, 0f), (-Diagonal, -Diagonal), (0f, -1f), (Diagonal, -Diagonal)];
    static readonly (int X, int Z)[] Sides = [(1, 0), (0, 1), (-1, 0), (0, -1)];

    /// <summary>The points round the hero he can walk straight to.</summary>
    public static IEnumerable<Vec3> Steps(KnownMap map, Vec3 hero) =>
        from units in StepUnits
        from way in Ways
        let to = new Vec3(hero.X + way.X * units, 0f, hero.Z + way.Z * units)
        where map.Ground.IsFloor(to.TileX, to.TileZ) && map.Ground.LineClear(hero.X, hero.Z, to.X, to.Z)
        select to;

    /// <summary>The step that ends farthest from a threat; null when none ends farther from it than he is.</summary>
    public static Vec3? StepAway(KnownMap map, Vec3 from, Vec3 threat)
    {
        var farther = Steps(map, from).Where(to => to.GroundDistanceTo(threat) > from.GroundDistanceTo(threat))
            .OrderByDescending(to => to.GroundDistanceTo(threat)).ToList();
        return farther.Count == 0 ? null : farther[0];
    }

    /// <summary>How many tiles the walk there is; null when no known way leads there.</summary>
    public static int? WalkLength(KnownMap map, Vec3 from, Vec3 to)
    {
        var path = PathTo(map, from, to);
        return path.Found ? path.Waypoints.Count : null;
    }

    /// <summary>Where to tap to get to <paramref name="to"/>: there, or while it is off screen the farthest point of the way that is on it.</summary>
    public static Vec3? TapToward(KnownMap map, Vec3 from, Vec3 to)
    {
        if (ScreenView.Shows(from, to) && map.Ground.IsFloor(to.TileX, to.TileZ)) return to;
        var shown = PathTo(map, from, to).Waypoints.TakeWhile(point => ScreenView.Shows(from, point)).ToList();
        return shown.Count == 0 ? null : shown[^1];
    }

    /// <summary>The nearest floor by walking that borders land never seen; null when all that can be reached has been.</summary>
    public static Vec3? Frontier(KnownMap map, Vec3 from)
    {
        var start = (X: from.TileX, Z: from.TileZ);
        var queue = new Queue<(int X, int Z)>([start]);
        var met = new HashSet<(int X, int Z)> { start };
        while (queue.TryDequeue(out var tile))
            foreach (var side in Sides)
            {
                var next = (X: tile.X + side.X, Z: tile.Z + side.Z);
                if (!map.Walls.InBounds(next.X, next.Z)) continue;
                if (!map.IsSeen(next.X, next.Z)) return new Vec3(tile.X + TileMap.TileCentre, 0f, tile.Z + TileMap.TileCentre);
                if (map.Ground.IsFloor(next.X, next.Z) && met.Add(next)) queue.Enqueue(next);
            }
        return null;
    }

    static PathResult PathTo(KnownMap map, Vec3 from, Vec3 to) =>
        Pathfinder.FindPath(map.Ground, (from.TileX, from.TileZ), (to.TileX, to.TileZ));
}
