using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>The enemies' part of a tick: who wakes, who acts in what order, and by which behaviour.</summary>
internal sealed class EnemyTurns
{
    readonly WorldState _state;
    readonly Awareness _awareness;
    readonly Crowd _crowd;
    readonly MeleeBehaviour _melee;
    readonly WindUpBehaviour _windUp;
    readonly ThrowerBehaviour _thrower;
    readonly AmbushBehaviour _ambush;
    readonly BurstBehaviour _burst;
    readonly HomeGroundBehaviour _homeGround;

    public EnemyTurns(WorldState state, EventLog events, Footing footing, Awareness awareness, Crowd crowd, Damage damage, Fireballs fireballs)
    {
        _state = state;
        _awareness = awareness;
        _crowd = crowd;
        var blows = new Blows(state, events, damage);
        _melee = new MeleeBehaviour(state, events, awareness, crowd, damage);
        _windUp = new WindUpBehaviour(state, awareness, crowd, blows);
        _thrower = new ThrowerBehaviour(state, footing, awareness, crowd, blows, fireballs);
        _ambush = new AmbushBehaviour(state, crowd, blows);
        _burst = new BurstBehaviour(state, awareness, crowd, blows, damage);
        _homeGround = new HomeGroundBehaviour(state, footing, crowd, blows, _windUp, new Refuges(state, footing));
    }

    /// <summary>
    /// Wakes the ambushers; then living enemies act in rank order (front first), each keeping its distance from those ahead; then leftover
    /// overlap is pushed out. Each action is to be run before the next is asked for.
    /// </summary>
    public IEnumerable<Action> TickActions()
    {
        yield return WakeAmbushers;
        var ranked = _crowd.RankedEnemies();
        var ahead = new List<Neighbour>(ranked.Count);
        foreach (var b in ranked)
            yield return () =>
            {
                if (!b.IsAlive) return; // a burst earlier in this tick can have killed it
                TakeTurn(b, ahead);
                if (b.IsAlive) ahead.Add(_crowd.NeighbourOf(b));
            };
        yield return () =>
        {
            ranked.RemoveAll(e => !e.IsAlive);
            _crowd.PushApart(ranked);
        };
    }

    void TakeTurn(Entity e, IReadOnlyList<Neighbour> ahead)
    {
        var type = _state.Balance.EnemyOf(e.Kind);
        BehaviourOf(e, type).Tick(e, type, ahead);
    }

    /// <summary>A disguised one is no enemy yet, so it is neither ranked nor in anything's way; it only watches for the hero.</summary>
    void WakeAmbushers()
    {
        foreach (var e in _state.Entities)
            if (e.IsDisguised && _awareness.Notices(e, _state.Balance.EnemyOf(e.Kind))) _awareness.Wake(e);
    }

    IEnemyBehaviour BehaviourOf(Entity e, EnemyType type) => type.Behaviour switch
    {
        EnemyBehaviour.Melee => _melee,
        EnemyBehaviour.WindUp => _windUp,
        EnemyBehaviour.KeepDistance => _thrower,
        EnemyBehaviour.Ambush => _ambush,
        EnemyBehaviour.Burst => _burst,
        EnemyBehaviour.HomeGround => _homeGround,
        _ => throw new InvalidOperationException($"enemy {e.Kind} has unknown behaviour {type.Behaviour}"),
    };
}
