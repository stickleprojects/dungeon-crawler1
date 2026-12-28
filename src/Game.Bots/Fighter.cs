using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Bots;

/// <summary>Fights what is near enough to matter: picks the monster, the weapon and the throw.</summary>
internal sealed class Fighter(BotSettings settings, Balance balance, Aim aim, LetBe letBe)
{
    /// <summary>A monster this near is met with the sword, or with a throw that needs no wind-up, in units. A banshee strikes from 1.2.</summary>
    const float NearUnits = 2.5f;
    /// <summary>As near as this, a monster is fought even round a corner.</summary>
    const float ClosestUnits = 2f;
    /// <summary>So many together are a crowd, and one who leads crowds backs off to this distance while his staff is not ready.</summary>
    const int CrowdSize = 3;
    const float CrowdKeptOffUnits = 4f;

    int? _swappedAt;

    public Choice? Decide(Self self, Sighting seen, KnownMap map)
    {
        if (settings.Weapons == BotWeapons.FireballOnly && !self.HasFireStaff) return null;
        var targets = seen.Monsters.Where(m => !letBe.Holds(m.Id, self.Tick) && Matters(self.Pos, m, map))
            .OrderBy(m => m.Pos.GroundDistanceTo(self.Pos)).ThenBy(m => m.Id).ToList();
        if (targets.Count == 0) return null;
        if (self.Casting) return Choice.Wait;

        var nearest = targets[0];
        float distance = nearest.Pos.GroundDistanceTo(self.Pos);
        bool crowd = settings.LeadsCrowds && settings.Weapons == BotWeapons.Both && self.HasFireStaff && targets.Count >= CrowdSize;
        if (crowd && self.Cooldown > 0 && distance < CrowdKeptOffUnits && StepBack(self, nearest.Pos, map) is Choice back) return back;

        var wanted = WeaponFor(self, distance, crowd && self.Cooldown == 0);
        if (wanted != self.Weapon && MaySwap(self.Tick))
        {
            _swappedAt = self.Tick;
            return new Choice(new SelectWeapon(wanted));
        }
        return self.Weapon == WeaponKind.Melee ? Swing(self, nearest) : Throw(self, targets, map, crowd);
    }

    /// <summary>In throwing range with no wall between, or very near.</summary>
    bool Matters(Vec3 hero, SeenMonster monster, KnownMap map)
    {
        float distance = hero.GroundDistanceTo(monster.Pos);
        if (distance <= ClosestUnits) return true;
        return distance <= balance.Fireball.Range && map.Walls.LineClear(hero.X, hero.Z, monster.Pos.X, monster.Pos.Z);
    }

    WeaponKind WeaponFor(Self self, float distance, bool throwIntoCrowd) => settings.Weapons switch
    {
        BotWeapons.SwordOnly => WeaponKind.Melee,
        BotWeapons.FireballOnly => WeaponKind.Fireball,
        _ => self.HasFireStaff && (distance > NearUnits || throwIntoCrowd) ? WeaponKind.Fireball : WeaponKind.Melee,
    };

    bool MaySwap(int tick) => _swappedAt is not int at || tick - at >= settings.SwapWaitTicks;

    static Choice Swing(Self self, SeenMonster target) =>
        self.Order == CommandOrder.Attack && self.OrderTargetId == target.Id ? Choice.Wait : new Choice(new Attack(target.Id));

    Choice Throw(Self self, IReadOnlyList<SeenMonster> targets, KnownMap map, bool crowd)
    {
        var nearest = targets[0];
        bool near = nearest.Pos.GroundDistanceTo(self.Pos) <= NearUnits;
        if (self.Cooldown > 0) return near && StepBack(self, nearest.Pos, map) is Choice back ? back : Choice.Wait;
        if (self.Order is CommandOrder.Attack or CommandOrder.InstantCast) return Choice.Wait; // the order given is not yet carried out
        if (near && self.HasInstantCast) return new Choice(new InstantCast(nearest.Id));

        var target = crowd ? ThickOf(targets) : nearest;
        var at = aim.At(new Vec3(target.Pos.X, 0f, target.Pos.Z));
        bool exact = settings.AimError <= 0f;
        float height = exact ? target.Pos.Y + balance.EnemyOf(target.Kind).AimHeight : 0f;
        if (!Lands(map, self.Pos, new Vec3(at.X, height, at.Z))) return WalkTo(self, target.Pos, map);
        return new Choice(exact ? new Attack(target.Id) : new Attack(at));
    }

    /// <summary>What the aim line shows: whether a throw from here gets there, or strikes a wall.</summary>
    static bool Lands(KnownMap map, Vec3 hero, Vec3 to)
    {
        var from = new Vec3(hero.X, GameConfig.FireballLaunchHeight, hero.Z);
        var trace = FireballTrace.Trace(map.Walls, from, to, GameConfig.FireballApex(hero.GroundDistanceTo(to)));
        return trace.Outcome == FireballOutcome.Landed;
    }

    /// <summary>The one whose splash would catch the most; of equals, the nearest.</summary>
    SeenMonster ThickOf(IReadOnlyList<SeenMonster> targets) =>
        targets.MaxBy(at => targets.Count(other => other.Pos.GroundDistanceTo(at.Pos) <= balance.Fireball.Splash))!;

    static Choice? StepBack(Self self, Vec3 threat, KnownMap map)
    {
        if (self.Order == CommandOrder.Move) return Choice.Wait;
        return Footwork.StepAway(map, self.Pos, threat) is Vec3 to ? new Choice(new MoveTo(to)) : null;
    }

    static Choice WalkTo(Self self, Vec3 to, KnownMap map)
    {
        if (self.Order == CommandOrder.Move || Footwork.TapToward(map, self.Pos, to) is not Vec3 tap) return Choice.Wait;
        return new Choice(new MoveTo(tap));
    }
}
