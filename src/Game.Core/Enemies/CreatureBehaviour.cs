using System;
using System.Collections.Generic;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>The states one way of fighting is built from, shared by every creature that fights that way.</summary>
internal class CreatureBehaviour
{
    readonly Dictionary<BrainState, CreatureState> _states = new();

    /// <summary>A state given twice throws.</summary>
    public CreatureBehaviour(params CreatureState[] states)
    {
        foreach (var state in states)
            if (!_states.TryAdd(state.Kind, state)) throw new ArgumentException($"state {state.Kind} is given twice", nameof(states));
    }

    /// <summary>What the creature is doing now; a state this behaviour does not have throws, naming it.</summary>
    public CreatureState StateFor(Entity creature)
    {
        var kind = WorldState.BrainOf(creature).State;
        return _states.TryGetValue(kind, out var state) ? state
            : throw new InvalidOperationException($"enemy {creature.Kind} has no state {kind}");
    }

    /// <summary>One tick of a living creature.</summary>
    public virtual void Tick(Entity creature) => StateFor(creature).Tick(creature);
}
