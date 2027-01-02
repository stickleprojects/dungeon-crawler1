using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Combat;

/// <summary>The fireballs in flight, the hero's and the enemies': launching them and what they do where they come down.</summary>
internal sealed class Fireballs(WorldState state, EventLog events, Damage damage)
{
    readonly List<Fireball> _fireballs = new();

    public IReadOnlyList<Fireball> Items => _fireballs;

    /// <summary>Where the hero's ball goes for an aim here: at the aim, or beyond his range at the floor where his reach towards it ends.</summary>
    public Vec3 HeroTarget(Vec3 aim)
    {
        var from = state.Hero.Pos;
        float distance = from.GroundDistanceTo(aim);
        float range = state.Balance.Fireball.Range;
        if (distance <= range) return aim;
        float share = range / distance;
        return new Vec3(from.X + (aim.X - from.X) * share, 0f, from.Z + (aim.Z - from.Z) * share);
    }

    /// <summary>Where a fireball the hero fired now at this point would land or hit.</summary>
    public FireballResult Preview(Vec3 aim)
    {
        var to = HeroTarget(aim);
        float d = state.Hero.Pos.GroundDistanceTo(to);
        var from = new Vec3(state.Hero.Pos.X, GameConfig.FireballLaunchHeight, state.Hero.Pos.Z);
        return FireballTrace.Trace(state.Map, from, to, GameConfig.FireballApex(d));
    }

    public void Launch(Entity thrower, float launchHeight, Vec3 target, float speed, float splash, int damageMin, int damageSpread)
    {
        var from = new Vec3(thrower.Pos.X, launchHeight, thrower.Pos.Z);
        float apex = GameConfig.FireballApex(from.GroundDistanceTo(target));
        var result = FireballTrace.Trace(state.Map, from, target, apex);
        int duration = Math.Max(1, (int)MathF.Ceiling(result.GroundLength * result.S / speed * GameConfig.TickRate));
        _fireballs.Add(new Fireball
        {
            OwnerId = thrower.Id,
            Splash = splash,
            DamageMin = damageMin,
            DamageSpread = damageSpread,
            Start = from,
            Target = target,
            Apex = apex,
            Result = result,
            Duration = duration,
        });
        events.Emit(EventKind.FireballLaunched, thrower.Id, null, from, 0);
    }

    public void Tick()
    {
        for (int i = _fireballs.Count - 1; i >= 0; i--)
        {
            var f = _fireballs[i];
            f.Age++;
            if (f.Age < f.Duration) continue;
            _fireballs.RemoveAt(i);
            if (f.Result.Outcome == FireballOutcome.HitWall)
            {
                events.Emit(EventKind.FireballHitWall, f.OwnerId, null, f.Result.Impact, 0);
                continue;
            }
            events.Emit(EventKind.FireballLanded, f.OwnerId, null, f.Result.Impact, 0);
            Splash(f);
        }
    }

    /// <summary>The hero's ball hurts the enemies round the impact, disguised ones too; an enemy's hurts only the hero.</summary>
    void Splash(Fireball f)
    {
        bool fromHero = f.OwnerId == state.Hero.Id;
        foreach (var e in state.Entities.ToArray())
            if ((fromHero ? TypeTables.IsEnemy(e.Kind) : e == state.Hero) && e.IsAlive && e.Pos.GroundDistanceTo(f.Result.Impact) <= f.Splash)
                damage.Deal(e, f.DamageMin + state.Rng.NextInt(0, f.DamageSpread), f.OwnerId);
    }
}
