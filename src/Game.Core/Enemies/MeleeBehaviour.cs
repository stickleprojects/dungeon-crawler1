using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary><see cref="EnemyBehaviour.Melee"/>: walks up and strikes without warning.</summary>
internal sealed class MeleeBehaviour(WorldState state, EventLog events, Awareness awareness, Crowd crowd, Damage damage) : IEnemyBehaviour
{
    public void Tick(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var hero = state.Hero;
        var brain = WorldState.BrainOf(e);
        if (!state.HeroInPlay) { brain.Become(BrainState.Idle); return; }

        switch (brain.State)
        {
            case BrainState.Idle:
                if (awareness.Notices(e, type)) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                if (state.Map.InReach(e.Pos, hero.Pos, type.AttackRange)) { brain.Become(BrainState.Attack); break; }
                crowd.Approach(e, type, hero.Pos, ahead);
                break;
            case BrainState.Attack:
                if (!state.Map.InReach(e.Pos, hero.Pos, type.LeashRange)) { brain.Become(BrainState.Approach); break; }
                e.Face(hero.Pos);
                if (brain.Cooldown == 0)
                {
                    int dmg = type.DamageMin + state.Rng.NextInt(0, type.DamageSpread);
                    events.Emit(EventKind.EnemyAttack, e.Id, hero.Id, hero.Pos, dmg);
                    damage.Deal(hero, dmg, e.Id);
                    brain.StartCooldown(type.AttackCooldown);
                }
                break;
            case BrainState.Dead or BrainState.WindUp or BrainState.Recover or BrainState.Waking:
                break; // states this behaviour never acts in
            default:
                throw new InvalidOperationException($"enemy {e.Kind} is in unknown state {brain.State}");
        }
    }
}
