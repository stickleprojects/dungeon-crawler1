using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Heroes;

/// <summary>What the hero can get at, from where he is or by walking. A fireball needs neither: it is thrown from where he stands.</summary>
internal sealed class HeroReach(WorldState state, Footing footing)
{
    public bool InSwordRange(Vec3 p) => state.Map.InReach(state.Hero.Pos, p, state.Balance.Sword.Range);

    /// <summary>Where the hero walks to for a blow at the target; null when nowhere he can walk to is in range.</summary>
    public Vec3? SpotToStrikeFrom(Vec3 target) => footing.HeroGround == state.Map
        ? target // no tile is blocked, so there is nothing to stand beside
        : StandingSpot.Toward(state.Map, footing.HeroGround, state.Hero.Pos, target, state.Balance.Sword.Range);

    public bool CanGetToStrike(Vec3 target)
    {
        var spot = SpotToStrikeFrom(target);
        return spot.HasValue && CanReach(spot.Value);
    }

    public bool CanReach(Vec3 p) =>
        footing.HeroGround.IsFloor(p.TileX, p.TileZ)
        && Pathfinder.FindPath(footing.HeroGround, (state.Hero.Pos.TileX, state.Hero.Pos.TileZ), (p.TileX, p.TileZ)).Found;
}
