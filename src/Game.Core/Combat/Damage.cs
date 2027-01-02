using System.Linq;
using Game.Core.Balancing;
using Game.Core.Enemies;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Core.State;

namespace Game.Core.Combat;

/// <summary>Hurting and killing, with what a death sets off: a burster's blast, an ambusher's chest.</summary>
internal sealed class Damage(WorldState state, EventLog events, Awareness awareness, ChestRewards rewards)
{
    public void Deal(Entity e, int amount, EntityId sourceId)
    {
        if (!e.IsAlive || (e == state.Hero && state.LevelCleared)) return; // a ball still in the air cannot undo a win
        awareness.Rouse(e);
        if (state.Immortal) { e.MarkHit(state.TickCount); events.Emit(EventKind.EntityDamaged, e.Id, sourceId, e.Pos, amount); return; }
        e.LoseHp(amount);
        e.MarkHit(state.TickCount);
        events.Emit(EventKind.EntityDamaged, e.Id, sourceId, e.Pos, amount);
        if (e.Hp <= 0) Die(e, sourceId);
    }

    /// <summary>Also how a burster goes when its fuse runs out: no blow is reported, only the death.</summary>
    public void Die(Entity e, EntityId sourceId)
    {
        e.LoseHp(e.Hp);
        e.MarkHit(state.TickCount); // the corpse's fade counts from here
        e.Brain?.Become(BrainState.Dead);
        e.Walker?.Stop();
        events.Emit(EventKind.EntityDied, e.Id, sourceId, e.Pos, 0);
        if (!TypeTables.IsEnemy(e.Kind)) return;
        var type = state.Balance.EnemyOf(e.Kind);
        if (type.Behaviour == EnemyBehaviour.Ambush) LeaveChest(e, sourceId);
        if (type.Behaviour == EnemyBehaviour.Burst) Explode(e, type);
    }

    /// <summary>
    /// Hurts the hero and every other enemy (disguised ones too) within reach of the blast that no wall shields. One it kills that
    /// also bursts does so at once, so bursts chain.
    /// </summary>
    public void Explode(Entity burster, EnemyType type)
    {
        var at = new Vec3(burster.Pos.X, burster.Pos.Y + type.AimHeight, burster.Pos.Z);
        events.Emit(EventKind.Burst, burster.Id, null, at, 0);
        foreach (var e in state.Entities.ToArray())
            if ((e == state.Hero || TypeTables.IsEnemy(e.Kind)) && e != burster && e.IsAlive && state.Map.InReach(burster.Pos, e.Pos, type.BurstRadius))
                Deal(e, type.DamageMin + state.Rng.NextInt(0, type.DamageSpread), burster.Id);
    }

    /// <summary>A dead ambusher drops where it is and lies open: its reward is the one a chest gives.</summary>
    void LeaveChest(Entity e, EntityId sourceId)
    {
        e.SetHeight(0f);
        rewards.Give(e, sourceId);
    }
}
