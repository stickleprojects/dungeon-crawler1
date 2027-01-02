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

    /// <summary>What opening a chest gives: a potion on the floor beside it, for the hero to fetch, or an item he now carries.</summary>
    public void Give(Entity chest, EntityId openerId)
    {
        events.Emit(EventKind.ChestOpened, chest.Id, openerId, chest.Pos, 0);
        var contents = chest.Openable?.Contents ?? ChestContents.HealingPotion; // a dead ambusher is not openable: it leaves a potion
        switch (contents)
        {
            case ChestContents.HealingPotion: DropPotion(chest); break;
            case ChestContents.FireStaff: GiveFireStaff(chest, openerId); break;
            case ChestContents.InstantCast: GiveInstantCast(chest, openerId); break;
            default: throw new InvalidOperationException($"chest {chest.Id} gives unknown {contents}");
        }
    }

    /// <summary>It is his at once: unlike a potion there is nothing to save it for. A hero who has one finds a potion instead.</summary>
    void GiveFireStaff(Entity chest, EntityId openerId)
    {
        if (state.HeroControl.TakeFireStaff()) events.Emit(EventKind.FireStaffFound, chest.Id, openerId, chest.Pos, 0);
        else DropPotion(chest);
    }

    /// <summary>His at once, staff or no staff: it works once he has one. A hero who has it finds a potion instead.</summary>
    void GiveInstantCast(Entity chest, EntityId openerId)
    {
        var loadout = state.Hero.Loadout;
        if (loadout.HasInstantCast)
        {
            DropPotion(chest);
            return;
        }
        loadout.Put(EquipSlot.Charm, TypeTables.InstantCastItem);
        events.Emit(EventKind.InstantCastFound, chest.Id, openerId, chest.Pos, 0);
    }

    void DropPotion(Entity chest)
    {
        var spot = DropSpot.For(footing.HeroGround, chest.Pos, state.Hero.Pos, GameConfig.PickupRange, HoldsSomething);
        var pickup = _pickups.Drop(PickupKind.HealingPotion, spot);
        events.Emit(EventKind.PickupDropped, chest.Id, null, pickup.Pos, 0, pickup.Id);
    }

    public void TakePickups()
    {
        if (state.HeroInPlay) _pickups.TakeWithin(state.Hero.Pos, GameConfig.PickupRange, TryTake);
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
                events.Emit(EventKind.PickupTaken, hero.Id, null, pickup.Pos, healed, pickup.Id);
                return true;
            default:
                throw new InvalidOperationException($"item {pickup.Id} has unknown kind {pickup.Kind}");
        }
    }
}
