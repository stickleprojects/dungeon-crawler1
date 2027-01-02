using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary><see cref="EnemyBehaviour.KeepDistance"/>: stays some way off and lobs balls of fire.</summary>
internal sealed class ThrowerBehaviour(WorldState state, Footing footing, Awareness awareness, Crowd crowd, Blows blows, Fireballs fireballs) : IEnemyBehaviour
{
    /// <summary>The attack cooldown runs from the start of the gather. It goes on moving while the cooldown runs.</summary>
    public void Tick(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var hero = state.Hero;
        var brain = WorldState.BrainOf(e);
        var ball = type.Ball ?? throw new InvalidOperationException($"enemy {e.Kind} has nothing to throw");
        if (!state.HeroInPlay) { brain.Become(BrainState.Idle); return; }

        switch (brain.State)
        {
            case BrainState.Idle:
                if (awareness.Notices(e, type)) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                if (brain.Cooldown == 0 && HasShot(e, type, ball)) blows.StartWindUp(e, type);
                else KeepDistance(e, type, ball, ahead);
                break;
            case BrainState.WindUp:
                e.Face(hero.Pos);
                if (brain.Cooldown > type.AttackCooldown - type.WindUpTicks) break;
                // At the spot where the hero stands now: the ball does not follow him.
                fireballs.Launch(e, ball.LaunchHeight, new Vec3(hero.Pos.X, 0f, hero.Pos.Z), ball.Speed, ball.Splash, type.DamageMin, type.DamageSpread);
                brain.Become(BrainState.Approach);
                break;
            case BrainState.Attack or BrainState.Dead or BrainState.Recover or BrainState.Waking:
                break; // states this behaviour never acts in
            default:
                throw new InvalidOperationException($"enemy {e.Kind} is in unknown state {brain.State}");
        }
    }

    /// <summary>The hero is in range and no wall would stop a ball thrown at him now.</summary>
    bool HasShot(Entity e, EnemyType type, ThrownBall ball)
    {
        var hero = state.Hero;
        float d = e.Pos.GroundDistanceTo(hero.Pos);
        if (d > type.AttackRange) return false;
        var from = new Vec3(e.Pos.X, ball.LaunchHeight, e.Pos.Z);
        var to = new Vec3(hero.Pos.X, 0f, hero.Pos.Z);
        return FireballTrace.Trace(state.Map, from, to, GameConfig.FireballApex(d)).Outcome != FireballOutcome.HitWall;
    }

    /// <summary>Comes closer to a hero who is far off or behind a wall, backs away from a near one, and else stays.</summary>
    void KeepDistance(Entity e, EnemyType type, ThrownBall ball, IReadOnlyList<Neighbour> ahead)
    {
        var hero = state.Hero.Pos;
        bool inSight = state.Map.LineClear(e.Pos.X, e.Pos.Z, hero.X, hero.Z);
        float d = e.Pos.GroundDistanceTo(hero);
        if (!inSight || d > ball.KeepFar) crowd.Approach(e, type, hero, ahead);
        else
        {
            WorldState.WalkerOf(e).Stop();
            if (d < ball.KeepNear) BackAway(e, type, hero, ahead);
        }
        if (inSight) e.Face(hero);
    }

    /// <summary>One step straight away from the threat, sliding along a wall; in a corner it stays.</summary>
    void BackAway(Entity e, EnemyType type, Vec3 threat, IReadOnlyList<Neighbour> ahead)
    {
        var from = e.Pos;
        float d = from.GroundDistanceTo(threat);
        if (d <= 0f) return; // on the same point there is no way to call "away"
        float awayX = (from.X - threat.X) / d, awayZ = (from.Z - threat.Z) / d;
        float step = footing.StepOf(e, type.Speed);
        var spacing = crowd.SpacingFor(e.Kind);
        var wanted = spacing.Clear(from, new Vec3(from.X + awayX * step, from.Y, from.Z + awayZ * step));
        var kept = spacing.Step(e.Id, from, wanted, new Vec3(from.X + awayX, from.Y, from.Z + awayZ), type.Spacing, step, ahead);
        if (!crowd.BlockedBySolid(e, from, kept)) Crowd.MoveEnemy(e, kept);
    }
}
