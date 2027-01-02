using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>A lit fuse: it runs out whatever the target does, and the creature stands still meanwhile, so it can be left behind.</summary>
internal sealed class WindUpExplosionState(ITargetLookup targets, WorldState state, Damage damage) : WindUpState(targets)
{
    /// <summary>Committed: it asks for no target, and just finishes.</summary>
    public override void Tick(Entity creature)
    {
        if (IsTimeUp(creature)) Detonate(creature);
    }

    /// <summary>The fuse lasts the whole cooldown.</summary>
    protected override bool IsTimeUp(Entity creature) => WorldState.BrainOf(creature).Cooldown == 0;

    protected override void ReleaseAttack(Entity creature, Entity target) => Detonate(creature);

    void Detonate(Entity creature)
    {
        if (!state.Immortal) { damage.Die(creature, creature.Id); return; }
        damage.Explode(creature); // the stress run keeps its enemies, so this one lives to burst again
        Become(creature, BrainState.Approach);
    }
}
