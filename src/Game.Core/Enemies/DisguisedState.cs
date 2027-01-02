using Game.Core.Entities;

namespace Game.Core.Enemies;

/// <summary>Idle while passing for a chest (<see cref="Entity.IsDisguised"/>): noticing its target, or being hurt, starts it waking.</summary>
internal sealed class DisguisedState(ITargetLookup targets, Awareness awareness) : IdleState(targets, awareness)
{
    readonly Awareness _awareness = awareness;

    public override void ReactToBeingHurt(Entity creature)
    {
        if (TryGetTarget(creature, out var target)) _awareness.Wake(creature, target);
    }

    protected override void RespondToNotice(Entity creature, Entity target) => _awareness.Wake(creature, target);
}
