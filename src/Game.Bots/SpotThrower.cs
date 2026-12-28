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
internal sealed class SpotThrower(BotSettings settings, Balance balance, LetBe letBe)
{
    /// <summary>How far he will go to reach a spot, in units.</summary>
    const float DetourUnits = 6f;
    /// <summary>Within this of the spot's middle he is on it.</summary>
    const float ThereUnits = 0.3f;

    readonly record struct Plan(Vec3 Spot, int TargetId);

    Plan? _plan;

    public Choice? Decide(Self self, Sighting seen, KnownMap map)
    {
        if (!settings.ThrowsFromSpots || settings.Weapons == BotWeapons.SwordOnly || !self.HasFireStaff) return null;
        if (_plan is Plan old && !seen.Monsters.Any(m => m.Id == old.TargetId && m.Still)) _plan = null;
        _plan ??= Find(self, seen, map);
        if (_plan is not Plan plan) return null;

        if (self.Pos.GroundDistanceTo(plan.Spot) > ThereUnits)
            return self.Order == CommandOrder.Move ? Choice.Wait : new Choice(new MoveTo(plan.Spot));
        if (self.Weapon != WeaponKind.Fireball) return new Choice(new SelectWeapon(WeaponKind.Fireball));
        if (self.Cooldown > 0 || self.Casting || self.Order == CommandOrder.Attack) return Choice.Wait;
        var target = seen.Monsters.First(m => m.Id == plan.TargetId).Pos;
        return new Choice(new Attack(new Vec3(target.X, 0f, target.Z)));
    }

    /// <summary>The spot whose throw catches the most sleepers; of equals, the nearest.</summary>
    Plan? Find(Self self, Sighting seen, KnownMap map)
    {
        var hidden = seen.Monsters
            .Where(m => m.Still && !letBe.Holds(m.Id, self.Tick) && !map.Walls.LineClear(self.Pos.X, self.Pos.Z, m.Pos.X, m.Pos.Z))
            .ToList();
        if (hidden.Count == 0) return null;
        var found =
            from spot in SpotsNear(self.Pos, map)
            where !Noticed(spot, seen.Monsters, map)
            from target in hidden
            where Reaches(map, spot, target.Pos)
            orderby hidden.Count(m => m.Pos.GroundDistanceTo(target.Pos) <= balance.Fireball.Splash) descending, spot.GroundDistanceTo(self.Pos)
            select new Plan(spot, target.Id);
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
                var spot = new Vec3(x + TileMap.TileCentre, 0f, z + TileMap.TileCentre);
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
