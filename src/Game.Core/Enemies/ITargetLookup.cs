using Game.Core.Entities;

namespace Game.Core.Enemies;

/// <summary>Works out who a creature is acting against.</summary>
internal interface ITargetLookup
{
    /// <summary>False when the creature has no target.</summary>
    bool TryGet(Entity creature, out Entity target);
}
