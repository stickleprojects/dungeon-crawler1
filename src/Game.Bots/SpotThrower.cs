using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;

namespace Game.Bots;

/// <summary>Knows the throwing spots: finds where a ball lobbed over a wall falls on monsters that have not noticed him, goes there and throws.</summary>
internal sealed class SpotThrower(BotSettings settings, Balance balance, FireballAim aim, LetBe letBe)
{
    /// <summary>How far he will go to reach a spot, in units.</summary>
    const float DetourUnits = 6f;
    /// <summary>Within this of the spot's middle he is on it.</summary>
    const float ThereUnits = 0.3f;

    /// <summary>A walk to a spot that has not ended in a throw after this long is given up: 10 s.</summary>
    const int PlanTicks = 10 * GameConfig.TickRate;

    readonly record struct Plan(Vec3 Spot, int TargetId, Vec3 Target, int Since);

    /// <summary>Those he has thrown at from a spot: once only, so a throw that wakes nothing does not hold him there.</summary>
    readonly HashSet<int> _thrownAt = new();
    Plan? _plan;

    public Choice? Decide(Self self, Sighting seen, KnownMap map)
    {
        if (!settings.ThrowsFromSpots || settings.Weapons == BotWeapons.SwordOnly || !self.HasFireStaff) return null;
        // His own throw is still to leave.
        if (_thrownAt.Count > 0 && self.Order == CommandOrder.Attack && self.OrderTargetId == HeroControl.NoTarget) return Choice.Wait;
        if (_plan is Plan old && Spoilt(old, self, seen))
        {
            if (self.Tick - old.Since >= PlanTicks) _thrownAt.Add(old.TargetId);
            _plan = null;
        }
        _plan ??= Find(self, seen, map);
        if (_plan is not Plan plan) return null;

        var target = plan.Target;
        // The spot was judged from its middle; a throw from beside it can clip the wall, so he goes on to the middle.
        bool there = self.Pos.GroundDistanceTo(plan.Spot) <= ThereUnits && Reaches(map, self.Pos, target);
        if (!there)
        {
            if (self.Order == CommandOrder.Move) return Choice.Wait;
            if (self.Pos.GroundDistanceTo(plan.Spot) > 0f) return new Choice(new MoveTo(plan.Spot));
            _thrownAt.Add(plan.TargetId); // on the very spot and still no way through: give it up
            _plan = null;
            return null;
        }
        if (self.Weapon != WeaponKind.Fireball) return new Choice(new SelectWeapon(WeaponKind.Fireball));
        if (self.Cooldown > 0) return Choice.Wait;
        _thrownAt.Add(plan.TargetId);
        _plan = null;
        var intended = new Vec3(target.X, 0f, target.Z);
        return new Choice(new Attack(aim.RollMissPoint(self.Pos, intended, map.Walls) ?? intended));
    }

    /// <summary>Too long about it, or the target is seen awake, or is gone from where the screen would show it.</summary>
    bool Spoilt(Plan plan, Self self, Sighting seen)
    {
        if (self.Tick - plan.Since >= PlanTicks) return true;
        if (seen.Monsters.FirstOrDefault(m => m.Id == plan.TargetId) is SeenMonster target) return !target.Still;
        return ScreenView.Shows(seen.From, plan.Target);
    }

    /// <summary>The spot whose throw catches the most sleepers; of equals, the nearest.</summary>
    Plan? Find(Self self, Sighting seen, KnownMap map)
    {
        var hidden = seen.Monsters
            .Where(m => m.Still && !_thrownAt.Contains(m.Id) && !letBe.IsStrikeRecentlyRefused(m.Id, self.Tick) && !map.Walls.LineClear(self.Pos.X, self.Pos.Z, m.Pos.X, m.Pos.Z))
            .ToList();
        if (hidden.Count == 0) return null;
        var found =
            from spot in SpotsNear(self.Pos, map)
            where !Noticed(spot, seen.Monsters, map)
            from target in hidden
            where Reaches(map, spot, target.Pos)
            orderby hidden.Count(m => m.Pos.GroundDistanceTo(target.Pos) <= balance.Fireball.Splash) descending, spot.GroundDistanceTo(self.Pos)
            select new Plan(spot, target.Id, target.Pos, self.Tick);
        foreach (var plan in found)
            if (Footwork.WalkLength(map, self.Pos, plan.Spot) is not null && ScreenView.Shows(self.Pos, plan.Spot)) return plan;
        return null;
    }

    static IEnumerable<Vec3> SpotsNear(Vec3 hero, KnownMap map)
    {
        int reach = (int)MathF.Ceiling(DetourUnits);
        for (int z = hero.TileZ - reach; z <= hero.TileZ + reach; z++)
            for (int x = hero.TileX - reach; x <= hero.TileX + reach; x++)
            {
                var spot = TileMap.CentreOf(x, z);
                if (map.Ground.IsFloor(x, z) && spot.GroundDistanceTo(hero) <= DetourUnits) yield return spot;
            }
    }

    bool Noticed(Vec3 spot, IReadOnlyList<SeenMonster> monsters, KnownMap map) => monsters.Any(m =>
        m.Pos.GroundDistanceTo(spot) <= balance.EnemyOf(m.Kind).AggroRange && map.Walls.LineClear(m.Pos.X, m.Pos.Z, spot.X, spot.Z));

    /// <summary>In range, and the lob clears every wall on the way down to the floor there.</summary>
    bool Reaches(KnownMap map, Vec3 spot, Vec3 target)
    {
        float distance = spot.GroundDistanceTo(target);
        if (distance > balance.Fireball.Range) return false;
        var from = new Vec3(spot.X, GameConfig.FireballLaunchHeight, spot.Z);
        var to = new Vec3(target.X, 0f, target.Z);
        return FireballTrace.Trace(map.Walls, from, to, GameConfig.FireballApex(distance)).Outcome == FireballOutcome.Landed;
    }
}
