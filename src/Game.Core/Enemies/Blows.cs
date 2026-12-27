using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Enemies;

/// <summary>The warned attack the behaviours share: the wind-up, and the blow that follows one.</summary>
internal sealed class Blows(WorldState state, EventLog events, Damage damage)
{
    /// <summary>It stops and fixes its facing; from now on it does not turn.</summary>
    public void StartWindUp(Entity e, EnemyType type)
    {
        WorldState.WalkerOf(e).Stop();
        e.Face(state.Hero.Pos);
        WorldState.BrainOf(e).Become(BrainState.WindUp);
        WorldState.BrainOf(e).StartCooldown(type.AttackCooldown);
        events.Emit(EventKind.EnemyWindUp, e.Id, state.Hero.Id, e.Pos, 0);
    }

    /// <summary>Hurts the hero only if he is still in reach and in front.</summary>
    public void Strike(Entity e, EnemyType type)
    {
        var hero = state.Hero;
        if (!state.Map.InReach(e.Pos, hero.Pos, type.AttackRange) || !e.IsFacing(hero.Pos, type.StrikeHalfAngle)) return;
        damage.Deal(hero, type.DamageMin + state.Rng.NextInt(0, type.DamageSpread), e.Id);
    }
}
