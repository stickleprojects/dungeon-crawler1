using Game.Core.Entities;

namespace Game.Core.Enemies;

/// <summary>Keeps turned to its target while it gapes, bites, and goes straight back to hopping after it.</summary>
internal sealed class WindUpBiteState(ITargetLookup targets, Blows blows) : WindUpState(targets)
{
    protected override void TrackTarget(Entity creature, Entity target) => creature.Face(target.Pos);

    protected override void ReleaseAttack(Entity creature, Entity target)
    {
        blows.Strike(creature, target);
        Become(creature, BrainState.Approach);
    }
}
