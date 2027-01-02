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

    /// <summary>Living enemies act in rank order (front first), each keeping its distance from those ahead; then leftover overlap is pushed out.</summary>
    public void Tick()
    {
        WakeAmbushers();
        var ranked = _crowd.RankedEnemies();
        var ahead = new List<Neighbour>(ranked.Count);
        foreach (var b in ranked)
        {
            if (!b.IsAlive) continue; // a burst earlier in this tick can have killed it
            var type = _state.Balance.EnemyOf(b.Kind);
            BehaviourOf(b, type).Tick(b, type, ahead);
            if (b.IsAlive) ahead.Add(_crowd.NeighbourOf(b));
        }
        ranked.RemoveAll(e => !e.IsAlive);
        _crowd.PushApart(ranked);
    }

    /// <summary>A disguised one is no enemy yet, so it is neither ranked nor in anything's way; it only watches for the hero.</summary>
    void WakeAmbushers()
    {
        if (!_state.HeroInPlay) return;
        foreach (var e in _state.Entities)
            if (e.IsDisguised && _awareness.Notices(e, _state.Balance.EnemyOf(e.Kind))) _awareness.Wake(e);
    }

    IEnemyBehaviour BehaviourOf(Entity e, EnemyType type) =>
        !Enum.IsDefined(type.Behaviour) ? throw new InvalidOperationException($"enemy {e.Kind} has unknown behaviour {type.Behaviour}")
        : type.Behaviour switch
        {
            EnemyBehaviour.Melee => _melee,
            EnemyBehaviour.WindUp => _windUp,
            EnemyBehaviour.KeepDistance => _thrower,
            EnemyBehaviour.Ambush => _ambush,
            EnemyBehaviour.Burst => _burst,
            EnemyBehaviour.HomeGround => _homeGround,
        };
}
