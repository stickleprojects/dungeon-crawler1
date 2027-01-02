using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>What a creature is doing. A state holds no creature's data, so one instance serves every creature that is built with it.</summary>
internal abstract class CreatureState(ITargetLookup targets)
{
    /// <summary>The value saved on the creature's brain that says it is in this state.</summary>
    public abstract BrainState Kind { get; }

    /// <summary>When a creature in this state moves in the crowd.</summary>
    public abstract CrowdMovePriority CrowdMovePriority { get; }

    /// <summary>It is walking along a path, so the length it has left to walk orders it among the other walkers.</summary>
    public virtual bool FollowsPath => false;

    /// <summary>One step of the game for a creature in this state.</summary>
    public abstract void Tick(Entity creature);

    /// <summary>The creature has just been hurt; most states go on as they were.</summary>
    public virtual void ReactToBeingHurt(Entity creature) { }

    /// <summary>Who the creature is acting against; false when it has no one.</summary>
    protected bool TryGetTarget(Entity creature, out Entity target) => targets.TryGet(creature, out target);

    protected static void Become(Entity creature, BrainState next) => WorldState.BrainOf(creature).Become(next);
}
