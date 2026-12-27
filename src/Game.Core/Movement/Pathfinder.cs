using System;
using System.Collections.Generic;
using Game.Core.Maps;

namespace Game.Core.Movement;

public sealed record PathResult(bool Found, IReadOnlyList<Vec3> Waypoints)
{
    public static readonly PathResult NotFound = new(false, Array.Empty<Vec3>());
}

/// <summary>
/// A* on the grid: 8 directions, no cutting through wall corners, deterministic tie-breaking. The cost of a step is the time it takes,
/// so a slowing tile is gone round when that is quicker.
/// </summary>
public static class Pathfinder
{
    static readonly (int dx, int dz)[] Dirs =
    {
        (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1),
    };

    /// <summary>The cost of one step on open floor, in tenths of a tile (a diagonal is about 1.4 tiles).</summary>
    const int StraightCost = 10, DiagonalCost = 14;

    /// <summary>Half the step is walked in each of its two tiles, each half taking longer the more its tile slows.</summary>
    static int StepCost(int open, float from, float to) => (int)MathF.Round(open * 0.5f / (1f - from) + open * 0.5f / (1f - to));

    /// <summary>
    /// Waypoints are the centres of the tiles to walk through, not including the start tile.
    /// An unreachable, blocked or out-of-map goal gives Found = false, never an exception.
    /// </summary>
    public static PathResult FindPath(TileMap map, (int X, int Z) start, (int X, int Z) goal)
    {
        if (!map.IsFloor(start.X, start.Z) || !map.IsFloor(goal.X, goal.Z)) return PathResult.NotFound;
        if (start == goal) return new PathResult(true, Array.Empty<Vec3>());

        int w = map.Width;
        int Idx(int x, int z) => z * w + x;
        var g = new int[w * map.Depth];
        var from = new int[w * map.Depth];
        var closed = new bool[w * map.Depth];
        Array.Fill(g, int.MaxValue);
        Array.Fill(from, -1);

        int H(int x, int z)
        {
            int dx = Math.Abs(x - goal.X), dz = Math.Abs(z - goal.Z);
            return StraightCost * (dx + dz) - (2 * StraightCost - DiagonalCost) * Math.Min(dx, dz); // octile
        }

        var open = new PriorityQueue<int, (int F, int H, int Idx)>();
        int s = Idx(start.X, start.Z);
        g[s] = 0;
        open.Enqueue(s, (H(start.X, start.Z), H(start.X, start.Z), s));

        while (open.Count > 0)
        {
            int cur = open.Dequeue();
            if (closed[cur]) continue;
            closed[cur] = true;
            int cx = cur % w, cz = cur / w;
            if (cx == goal.X && cz == goal.Z) return Build(from, cur, w);

            foreach (var (dx, dz) in Dirs)
            {
                int nx = cx + dx, nz = cz + dz;
                if (!map.IsFloor(nx, nz)) continue;
                bool diagonal = dx != 0 && dz != 0;
                if (diagonal && (!map.IsFloor(cx + dx, cz) || !map.IsFloor(cx, cz + dz))) continue; // corner
                int n = Idx(nx, nz);
                if (closed[n]) continue;
                int ng = g[cur] + StepCost(diagonal ? DiagonalCost : StraightCost, map.HindranceAt(cx, cz), map.HindranceAt(nx, nz));
                if (ng >= g[n]) continue;
                g[n] = ng; from[n] = cur;
                int h = H(nx, nz);
                open.Enqueue(n, (ng + h, h, n));
            }
        }
        return PathResult.NotFound;
    }

    static PathResult Build(int[] from, int goalIdx, int w)
    {
        var list = new List<Vec3>();
        for (int i = goalIdx; from[i] != -1; i = from[i]) list.Add(new Vec3(i % w + TileMap.TileCentre, 0f, i / w + TileMap.TileCentre));
        list.Reverse();
        return new PathResult(true, list);
    }
}
