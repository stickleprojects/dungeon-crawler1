using System;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary><see cref="EnemyBehaviour.HomeGround"/>: a behaviour that also looks after its wounds, whatever it is doing.</summary>
internal sealed class HomeGroundBehaviour(WorldState state, Footing footing, Refuges refuges, params CreatureState[] states)
    : CreatureBehaviour(states)
{
    public override void Tick(Entity creature)
    {
        var home = HomeOf(creature);
        SeekOrLeaveRefuge(creature, home);
        if (WorldState.BrainOf(creature).Refuge.HasValue) HealAtHome(creature, home);
        base.Tick(creature);
    }

    static HomeGround HomeOf(Entity creature) =>
        WorldState.StatBlockOf(creature).Home ?? throw new InvalidOperationException($"enemy {creature.Kind} has no home ground");

    /// <summary>An awake one below its retreat share of hit points picks a refuge; a whole one leaves it.</summary>
    void SeekOrLeaveRefuge(Entity creature, HomeGround home)
    {
        var brain = WorldState.BrainOf(creature);
        if (creature.Hp >= creature.MaxHp) brain.TakeRefuge(null);
        else if (brain.Refuge == null && brain.State != BrainState.Idle && creature.Hp * 100 < creature.MaxHp * home.RetreatPercent)
            brain.TakeRefuge(refuges.For(creature, home));
    }

    void HealAtHome(Entity creature, HomeGround home)
    {
        if (state.TickCount % home.HealIntervalTicks == 0 && footing.IsOnHome(creature, home)) creature.Heal(1);
    }
}
