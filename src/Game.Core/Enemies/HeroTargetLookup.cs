using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>Every monster's target is the hero.</summary>
internal sealed class HeroTargetLookup(WorldState state) : ITargetLookup
{
    public bool TryGet(Entity creature, out Entity target)
    {
        target = state.Hero;
        return true;
    }
}
