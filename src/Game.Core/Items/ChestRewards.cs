using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Items;

/// <summary>What chests give, and the hero picking it up off the floor.</summary>
internal sealed class ChestRewards(WorldState state, EventLog events, Footing footing)
{
    readonly FloorPickups _pickups = new();

    /// <summary>What lies on the floor for the hero to walk over.</summary>
    public IReadOnlyList<Pickup> Items => _pickups.Items;

    /// <summary>What opening a chest gives: an item on the floor beside it, for the hero to fetch.</summary>
    public void Give(Entity chest, int openerId)
    {
        events.Emit(EventKind.ChestOpened, chest.Id, openerId, chest.Pos, 0);
        var spot = DropSpot.For(footing.HeroGround, chest.Pos, state.Hero.Pos, GameConfig.PickupRange, HoldsSomething);
        var pickup = _pickups.Drop(PickupKind.HealingPotion, spot);
        events.Emit(EventKind.PickupDropped, chest.Id, pickup.Id, pickup.Pos, 0);
    }

    public void TakePickups()
    {
        if (state.Hero.IsAlive) _pickups.TakeWithin(state.Hero.Pos, GameConfig.PickupRange, TryTake);
    }

    /// <summary>A tile with a chest (or what passes for one) or an item already on it.</summary>
    bool HoldsSomething(int tileX, int tileZ) =>
        _pickups.IsOn(tileX, tileZ) || state.Entities.Any(e => e.LooksLikeChest && e.Pos.TileX == tileX && e.Pos.TileZ == tileZ);

    /// <summary>False leaves it lying: a healing potion is not wasted on a hero at full health.</summary>
    bool TryTake(Pickup pickup)
    {
        var hero = state.Hero;
        switch (pickup.Kind)
        {
            case PickupKind.HealingPotion:
                if (hero.Hp >= hero.MaxHp) return false;
                int healed = hero.Heal(state.Balance.HealingPotion.Heal);
                events.Emit(EventKind.PickupTaken, hero.Id, pickup.Id, pickup.Pos, healed);
                return true;
            default:
                throw new InvalidOperationException($"item {pickup.Id} has unknown kind {pickup.Kind}");
        }
    }
}
