using System;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Keeps its distance, and on a clear throw with its cooldown over, winds up.</summary>
internal sealed class ThrowerApproachState(ITargetLookup targets, WorldState state, Footing footing, Crowd crowd, Blows blows) : ApproachState(targets)
{
    /// <summary>What it throws; throws, naming the kind, for a creature with nothing to throw.</summary>
    public static ThrownBall BallOf(Entity creature) =>
        WorldState.StatBlockOf(creature).Ball ?? throw new InvalidOperationException($"enemy {creature.Kind} has nothing to throw");

    /// <summary>The attack cooldown runs from the start of the gather. It goes on moving while the cooldown runs.</summary>
    protected override void Advance(Entity creature, Entity target)
    {
        if (WorldState.BrainOf(creature).Cooldown == 0 && HasShot(creature, target)) blows.StartWindUp(creature, target);
        else KeepDistance(creature, target);
    }

    /// <summary>The target is in range and no wall would stop a ball thrown at it now.</summary>
    bool HasShot(Entity creature, Entity target)
    {
        float d = creature.Pos.GroundDistanceTo(target.Pos);
        if (d > WorldState.StatBlockOf(creature).AttackRange) return false;
        var from = new Vec3(creature.Pos.X, BallOf(creature).LaunchHeight, creature.Pos.Z);
        var to = new Vec3(target.Pos.X, 0f, target.Pos.Z);
        return FireballTrace.Trace(state.Map, from, to, GameConfig.FireballApex(d)).Outcome != FireballOutcome.HitWall;
    }

    /// <summary>Comes closer to a target that is far off or behind a wall, backs away from a near one, and else stays.</summary>
    void KeepDistance(Entity creature, Entity target)
    {
        var at = target.Pos;
        var ball = BallOf(creature);
        bool inSight = state.Map.LineClear(creature.Pos.X, creature.Pos.Z, at.X, at.Z);
        float d = creature.Pos.GroundDistanceTo(at);
        if (!inSight || d > ball.KeepFar) crowd.Approach(creature, at);
        else
        {
            WorldState.WalkerOf(creature).Stop();
            if (d < ball.KeepNear) BackAway(creature, at);
        }
        if (inSight) creature.Face(at);
    }

    /// <summary>One step straight away from the threat, sliding along a wall; in a corner it stays.</summary>
    void BackAway(Entity creature, Vec3 threat)
    {
        var from = creature.Pos;
        float d = from.GroundDistanceTo(threat);
        if (d <= 0f) return; // on the same point there is no way to call "away"
        var type = WorldState.StatBlockOf(creature);
        float awayX = (from.X - threat.X) / d, awayZ = (from.Z - threat.Z) / d;
        float step = footing.StepOf(creature, type.Speed);
        var spacing = crowd.SpacingFor(creature.Kind);
        var wanted = spacing.Clear(from, new Vec3(from.X + awayX * step, from.Y, from.Z + awayZ * step));
        var kept = spacing.Step(creature.Id, from, wanted, new Vec3(from.X + awayX, from.Y, from.Z + awayZ), type.Spacing, step, crowd.Ahead);
        if (!crowd.BlockedBySolid(creature, from, kept)) Crowd.MoveEnemy(creature, kept);
    }
}
