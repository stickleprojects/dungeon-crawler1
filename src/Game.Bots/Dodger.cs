using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;

namespace Game.Bots;

/// <summary>Gets the hero out of the way of the blows and balls he is warned of, as often as his skill allows.</summary>
internal sealed class Dodger(BotSettings settings, Balance balance, Rng rng)
{
    const int WholePercent = 100;
    /// <summary>How far past the edge of a blow or a splash he steps, in units and in radians: with none he ends on the edge and is hit.</summary>
    const float MarginUnits = 0.3f, MarginRadians = 0.2f;

    /// <summary>One thing to get away from. A thrower gathering its ball has no edge: he keeps walking across its aim.</summary>
    readonly record struct Danger(Vec3 From, float Radius, float Facing, float HalfAngle, bool Thrower);

    /// <summary>For each attacker now warning, whether this warning is one he gets out of the way of.</summary>
    readonly SortedDictionary<EntityId, bool> _heeded = new();
    Vec3? _goingTo;

    public Choice? Decide(Self self, Sighting seen, KnownMap map)
    {
        var dangers = DangersIn(seen).ToList();
        foreach (var over in _heeded.Keys.Where(id => dangers.All(d => d.Source != id)).ToList()) _heeded.Remove(over);
        foreach (var (source, _) in dangers)
            if (!_heeded.ContainsKey(source)) _heeded[source] = rng.NextInt(0, WholePercent) < settings.DodgePercent;

        var near = dangers.Where(d => _heeded[d.Source] && Threatens(d.Danger, self.Pos, map)).Select(d => d.Danger).ToList();
        if (near.Count == 0)
        {
            _goingTo = null;
            return null;
        }
        // On his way out already, or out: he does not walk back in while the warning lasts.
        bool onTheWay = self.Order == CommandOrder.Move && _goingTo.HasValue && near.All(d => d.Thrower || Clear(d, _goingTo.Value));
        if (onTheWay || near.All(d => !d.Thrower && Clear(d, self.Pos))) return Choice.Wait;
        _goingTo = BestStep(near, self.Pos, map);
        return _goingTo.HasValue ? new Choice(new MoveTo(_goingTo.Value)) : null; // nowhere to go: fight on
    }

    IEnumerable<(EntityId Source, Danger Danger)> DangersIn(Sighting seen)
    {
        foreach (var monster in seen.Monsters.Where(m => m.Warning))
        {
            var type = balance.EnemyOf(monster.Kind);
            var danger = type.Behaviour switch
            {
                EnemyBehaviour.KeepDistance => new Danger(monster.Pos, type.AttackRange, 0f, MathF.PI, Thrower: true),
                EnemyBehaviour.Burst => new Danger(monster.Pos, type.BurstRadius, 0f, MathF.PI, Thrower: false),
                _ => new Danger(monster.Pos, type.AttackRange, monster.Facing, type.StrikeHalfAngle, Thrower: false),
            };
            yield return (monster.Id, danger);
        }
        foreach (var ball in seen.Balls) yield return (ball.OwnerId, new Danger(ball.Landing, ball.Splash, 0f, MathF.PI, Thrower: false));
    }

    static bool Threatens(Danger danger, Vec3 hero, KnownMap map) =>
        hero.GroundDistanceTo(danger.From) <= danger.Radius + MarginUnits
        && (!danger.Thrower || map.Walls.LineClear(danger.From.X, danger.From.Z, hero.X, hero.Z));

    /// <summary>Out of its reach, or out of the arc it strikes in.</summary>
    static bool Clear(Danger danger, Vec3 at)
    {
        if (at.GroundDistanceTo(danger.From) > danger.Radius + MarginUnits) return true;
        float turn = MathF.IEEERemainder(DeterministicMath.Atan2(at.X - danger.From.X, at.Z - danger.From.Z) - danger.Facing, MathF.Tau);
        return MathF.Abs(turn) > danger.HalfAngle + MarginRadians;
    }

    /// <summary>The step that is clear of most dangers; then, for one who knows to, behind a wall from a thrower; then the farthest out.</summary>
    Vec3? BestStep(IReadOnlyList<Danger> dangers, Vec3 hero, KnownMap map)
    {
        var steps = Footwork.Steps(map, hero)
            .OrderByDescending(to => dangers.Count(d => !d.Thrower && Clear(d, to)))
            .ThenByDescending(to => settings.UsesCover ? dangers.Count(d => d.Thrower && !map.Walls.LineClear(d.From.X, d.From.Z, to.X, to.Z)) : 0)
            .ThenByDescending(to => dangers.Sum(d => d.Thrower ? Across(d.From, hero, to) : to.GroundDistanceTo(d.From)))
            .ToList();
        return steps.Count == 0 ? null : steps[0];
    }

    /// <summary>How far a step takes him sideways from the line of a throw.</summary>
    static float Across(Vec3 thrower, Vec3 hero, Vec3 to)
    {
        float length = hero.GroundDistanceTo(thrower);
        if (length <= 0f) return 0f;
        return MathF.Abs((hero.X - thrower.X) * (to.Z - hero.Z) - (hero.Z - thrower.Z) * (to.X - hero.X)) / length;
    }
}
