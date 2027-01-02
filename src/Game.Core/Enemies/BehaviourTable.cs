using System;
using System.Collections.Generic;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>The one behaviour of each way of fighting, built from its states.</summary>
internal sealed class BehaviourTable
{
    readonly Dictionary<EnemyBehaviour, CreatureBehaviour> _behaviours;

    public BehaviourTable(
        WorldState state, EventLog events, Footing footing, Awareness awareness, Crowd crowd, Damage damage, Fireballs fireballs)
    {
        var targets = new HeroTargetLookup(state);
        var blows = new Blows(state, events, damage);
        var idle = new IdleState(targets, awareness);
        var recover = new RecoverState(targets);
        var strike = new WindUpMeleeState(targets, blows);
        var homeApproach = new HomeGroundApproachState(targets, state, footing, crowd, blows);
        _behaviours = new()
        {
            [EnemyBehaviour.Melee] = new(idle, new MeleeApproachState(targets, state, crowd), new MeleeAttackState(targets, state, events, damage)),
            [EnemyBehaviour.WindUp] = new(idle, new WindUpApproachState(targets, state, crowd, blows), strike, recover),
            [EnemyBehaviour.KeepDistance] =
                new(idle, new ThrowerApproachState(targets, state, footing, crowd, blows), new WindUpFireballState(targets, fireballs)),
            [EnemyBehaviour.Ambush] = new(
                new DisguisedState(targets, awareness), new WakingState(targets), new HopApproachState(targets, state, crowd, blows),
                new WindUpBiteState(targets, blows)),
            [EnemyBehaviour.Burst] =
                new(idle, new BurstApproachState(targets, state, crowd, blows), new WindUpExplosionState(targets, state, damage)),
            [EnemyBehaviour.HomeGround] = new HomeGroundBehaviour(
                state, footing, new Refuges(state, footing), idle, homeApproach, strike, new HomeGroundRecoverState(targets, homeApproach)),
        };
    }

    /// <summary>The behaviour of this enemy; throws, naming its kind, for a way of fighting that has none.</summary>
    public CreatureBehaviour For(Entity creature)
    {
        var way = WorldState.StatBlockOf(creature).Behaviour;
        return _behaviours.TryGetValue(way, out var behaviour) ? behaviour
            : throw new InvalidOperationException($"enemy {creature.Kind} has unknown behaviour {way}");
    }
}
