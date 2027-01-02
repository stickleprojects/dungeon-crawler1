using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Keeps turned to its target while it gathers a ball of fire, then throws it.</summary>
internal sealed class WindUpFireballState(ITargetLookup targets, Fireballs fireballs) : WindUpState(targets)
{
    protected override void TrackTarget(Entity creature, Entity target) => creature.Face(target.Pos);

    protected override void ReleaseAttack(Entity creature, Entity target)
    {
        creature.Face(target.Pos);
        var type = WorldState.StatBlockOf(creature);
        var ball = ThrowerApproachState.BallOf(creature);
        // At the spot where the target stands now: the ball does not follow it.
        fireballs.Launch(creature, ball.LaunchHeight, new Vec3(target.Pos.X, 0f, target.Pos.Z), ball.Speed, ball.Splash, type.DamageMin, type.DamageSpread);
        Become(creature, BrainState.Approach);
    }
}
