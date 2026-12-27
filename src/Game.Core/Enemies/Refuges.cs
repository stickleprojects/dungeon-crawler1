using System.Linq;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Where on its home ground a hurt home dweller can go to rest.</summary>
internal sealed class Refuges(WorldState state, Footing footing)
{
    /// <summary>
    /// The nearest tile of its home terrain that it has a path to and no other enemy has taken, one with no tile round it (corners
    /// too) that the hero can stand on before any other: out of a sword's way. Null when there is none.
    /// </summary>
    public Vec3? For(Entity e, HomeGround home)
    {
        var map = state.Map;
        var ground = footing.GroundOf(e.Kind);
        var spots =
            from x in Enumerable.Range(0, map.Width)
            from z in Enumerable.Range(0, map.Depth)
            where map.TerrainAt(x, z) == home.Terrain && ground.IsFloor(x, z)
            let spot = new Vec3(x + TileMap.TileCentre, 0f, z + TileMap.TileCentre)
            where !Taken(e, spot)
            orderby BesideHeroGround(x, z), e.Pos.GroundDistanceTo(spot), x, z
            select spot;
        foreach (var spot in spots)
            if (Pathfinder.FindPath(ground, (e.Pos.TileX, e.Pos.TileZ), (spot.TileX, spot.TileZ)).Found) return spot;
        return null;
    }

    bool BesideHeroGround(int x, int z)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (footing.HeroGround.IsFloor(x + dx, z + dz)) return true;
        return false;
    }

    /// <summary>Another enemy rests there, or is making for it: going there too, it would be stopped short.</summary>
    bool Taken(Entity seeker, Vec3 spot)
    {
        float room = state.Balance.EnemyOf(seeker.Kind).Spacing;
        foreach (var other in state.Entities)
        {
            if (other == seeker || !other.IsEnemy || !other.IsAlive) continue;
            var claimed = WorldState.BrainOf(other).Refuge ?? (other.IsMoving ? null : other.Pos);
            if (claimed.HasValue && claimed.Value.GroundDistanceTo(spot) < room) return true;
        }
        return false;
    }
}
