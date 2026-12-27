using Game.Core.Combat;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Heroes;

/// <summary>What the hero can get at with his weapon, from where he is or by walking.</summary>
internal sealed class HeroReach(WorldState state, Footing footing)
{
    public bool InAttackRange(Vec3 p) => state.HeroControl.Weapon == WeaponKind.Melee
        ? state.Map.InReach(state.Hero.Pos, p, state.Balance.Sword.Range)
        : state.Hero.Pos.GroundDistanceTo(p) <= state.Balance.Fireball.Range;

    /// <summary>Where the hero walks to for a blow or a shot at the target; null when nowhere he can walk to is in range.</summary>
    public Vec3? SpotToAttackFrom(Vec3 target) => footing.HeroGround == state.Map
        ? target // no tile is blocked, so there is nothing to stand beside
        : StandingSpot.Toward(state.Map, footing.HeroGround, state.Hero.Pos, target,
            state.HeroControl.Weapon == WeaponKind.Melee ? state.Balance.Sword.Range : state.Balance.Fireball.Range);

    public bool CanGetInRange(Vec3 target)
    {
        var spot = SpotToAttackFrom(target);
        return spot.HasValue && CanReach(spot.Value);
    }

    public bool CanReach(Vec3 p) =>
        footing.HeroGround.IsFloor(p.TileX, p.TileZ)
        && Pathfinder.FindPath(footing.HeroGround, (state.Hero.Pos.TileX, state.Hero.Pos.TileZ), (p.TileX, p.TileZ)).Found;
}
