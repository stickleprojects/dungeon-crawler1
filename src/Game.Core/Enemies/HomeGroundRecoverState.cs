using Game.Core.Entities;

namespace Game.Core.Enemies;

/// <summary>One running for home does not stand out a bite's cooldown where it is: it sets off on the same tick.</summary>
internal sealed class HomeGroundRecoverState(ITargetLookup targets, HomeGroundApproachState approach) : RecoverState(targets)
{
    public override void Tick(Entity creature)
    {
        if (!approach.IsFleeing(creature)) { base.Tick(creature); return; }
        Become(creature, approach.Kind);
        approach.Tick(creature);
    }
}
