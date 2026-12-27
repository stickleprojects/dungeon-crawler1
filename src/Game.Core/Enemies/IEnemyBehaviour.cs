using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Movement;

namespace Game.Core.Enemies;

/// <summary>One way of fighting (an <see cref="EnemyBehaviour"/>).</summary>
internal interface IEnemyBehaviour
{
    /// <summary>One tick of a living enemy; <paramref name="ahead"/> holds those ranked before it, which it keeps clear of.</summary>
    void Tick(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead);
}
