using System.Linq;
using Game.Core.Maps;

namespace Game.Core.Movement;

/// <summary>Where to walk to when the target itself is somewhere the walker cannot go, such as on or across terrain that bars it.</summary>
public static class StandingSpot
{
    /// <summary>
    /// The target itself when there is a path to its tile; else the centre of a tile within <paramref name="range"/> of it, with no wall
    /// between, that there is a path to: the one nearest the target, then nearest <paramref name="from"/>. Null when there is none.
    /// </summary>
    /// <param name="walls">The real walls, which stop a blow.</param>
    /// <param name="walkable">The map as the walker finds it (<see cref="TileMap.For"/>).</param>
    public static Vec3? Toward(TileMap walls, TileMap walkable, Vec3 from, Vec3 target, float range)
    {
        bool Reaches(Vec3 spot) => Pathfinder.FindPath(walkable, (from.TileX, from.TileZ), (spot.TileX, spot.TileZ)).Found;
        if (Reaches(target)) return target;
        int reach = (int)System.MathF.Ceiling(range);
        var candidates =
            from x in Enumerable.Range(target.TileX - reach, 2 * reach + 1)
            from z in Enumerable.Range(target.TileZ - reach, 2 * reach + 1)
            where walkable.IsFloor(x, z)
            let spot = new Vec3(x + 0.5f, 0f, z + 0.5f)
            where spot.GroundDistanceTo(target) <= range && walls.LineClear(spot.X, spot.Z, target.X, target.Z)
            orderby spot.GroundDistanceTo(target), spot.GroundDistanceTo(@from), x, z
            select spot;
        foreach (var spot in candidates)
            if (Reaches(spot)) return spot;
        return null;
    }
}
