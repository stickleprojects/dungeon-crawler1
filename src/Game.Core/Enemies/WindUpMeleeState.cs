using Game.Core.Entities;

namespace Game.Core.Enemies;

/// <summary>Strikes where it faces, then recovers.</summary>
internal sealed class WindUpMeleeState(ITargetLookup targets, Blows blows) : WindUpState(targets)
{
    protected override void ReleaseAttack(Entity creature, Entity target)
    {
        blows.Strike(creature, target);
        Become(creature, BrainState.Recover);
    }
}
