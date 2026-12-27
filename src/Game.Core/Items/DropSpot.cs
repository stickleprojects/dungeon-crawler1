using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Maps;
using Game.Core.Movement;

namespace Game.Core.Items;

/// <summary>Where something that falls out of a chest lands: the centre of a tile beside it that the hero can walk to. No randomness.</summary>
public static class DropSpot
{
    /// <summary>The tiles round the chest's, the ones towards the viewer (+x, +z) first.</summary>
    static readonly (int X, int Z)[] Beside = { (0, 1), (1, 0), (1, 1), (-1, 1), (1, -1), (-1, 0), (0, -1), (-1, -1) };

    /// <summary>The steps from a tile to those whose walls are drawn over it.</summary>
    static readonly (int X, int Z)[] TowardsViewer = { (0, 1), (1, 0), (1, 1) };

    /// <summary>
    /// A tile beside the chest, preferring one no wall is drawn over, else the chest's own tile; never one within
    /// <paramref name="clearOfHero"/> of the hero, who must walk to it. With none at all, where the hero stands.
    /// </summary>
    /// <param name="ground">The map as the hero's feet find it.</param>
    /// <param name="isTaken">Whether a tile already holds a chest or an item.</param>
    public static Vec3 For(TileMap ground, Vec3 chest, Vec3 hero, float clearOfHero, Func<int, int, bool> isTaken)
    {
        bool Fits(Vec3 spot) =>
            ground.IsFloor(spot.TileX, spot.TileZ)
            && spot.GroundDistanceTo(hero) > clearOfHero
            && ground.LineClear(chest.X, chest.Z, spot.X, spot.Z)
            && Pathfinder.FindPath(ground, (hero.TileX, hero.TileZ), (spot.TileX, spot.TileZ)).Found;

        var beside = Beside
            .Where(step => !isTaken(chest.TileX + step.X, chest.TileZ + step.Z))
            .Select(step => Centre(chest.TileX + step.X, chest.TileZ + step.Z))
            .OrderBy(spot => IsBehindWall(ground, spot)); // a stable sort: otherwise the order above
        foreach (var spot in beside.Append(Centre(chest.TileX, chest.TileZ)))
            if (Fits(spot)) return spot;
        return new Vec3(hero.X, 0f, hero.Z);
    }

    static bool IsBehindWall(TileMap ground, Vec3 spot) =>
        TowardsViewer.Any(step => ground.HeightAt(spot.TileX + step.X, spot.TileZ + step.Z) > 0f);

    static Vec3 Centre(int tileX, int tileZ) => new(tileX + TileMap.TileCentre, 0f, tileZ + TileMap.TileCentre);
}
