using System.Collections.Generic;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Items;

namespace Game.Core.State;

/// <summary>Fingerprints a world's whole state. The order things are mixed in is part of the value.</summary>
internal static class StateHasher
{
    const ulong LevelClearedMark = 1, NoFireStaffMark = 2;
    /// <summary>What no target and an empty slot mix in. Changing either changes every pinned and recorded hash.</summary>
    const int NoTargetId = -1, NoItemId = 0;

    public static ulong Hash(WorldState state, IReadOnlyList<Fireball> fireballs, IReadOnlyList<Pickup> pickups)
    {
        var hash = new Fnv1a();
        void Mix(ulong v) => hash.Mix(v);
        void MixF(float f) => hash.Mix(f);

        Mix((ulong)state.TickCount); Mix(state.Rng.State);
        // Every entity mixes the same fields in the same order; a part it lacks mixes that part's empty value.
        foreach (var e in state.Entities)
        {
            var control = e.Control;
            Mix((ulong)e.Id.Value); Mix((ulong)e.Kind); Mix((ulong)e.Hp); Mix((ulong)e.Cooldown);
            MixF(e.Pos.X); MixF(e.Pos.Y); MixF(e.Pos.Z); MixF(e.Facing);
            Mix((ulong)(e.Brain?.State ?? BrainState.Idle)); Mix((ulong)(e.Brain?.HopTick ?? 0));
            Mix((ulong)(control?.Order ?? CommandOrder.None));
            Mix((ulong)((control?.OrderTargetId?.Value ?? NoTargetId) + 1));
            Mix((ulong)(control?.Weapon ?? default));
            Mix((ulong)(control?.CastTicks ?? 0)); Mix((ulong)((control?.CastTargetId?.Value ?? NoTargetId) + 1));
            MixF(control?.CastPoint?.X ?? 0f); MixF(control?.CastPoint?.Z ?? 0f);
            Mix(e.Loadout.TorchLit ? 1UL : 0UL);
            // The instant cast's slot only when filled, so that a world without it hashes as before there was the slot.
            var items = e.Loadout.Items;
            for (int slot = 0; slot < items.Count; slot++)
                if (slot != (int)EquipSlot.Charm || items[slot] != null) Mix((ulong)(items[slot]?.Value ?? NoItemId));
            // Only when there is one, so that worlds without home dwellers hash as before.
            if (e.Brain?.Refuge is Vec3 refuge) { MixF(refuge.X); MixF(refuge.Z); }
            Mix(e.IsOpened ? 1UL : 0UL); Mix((ulong)(e.Walker?.Index ?? 0)); Mix((ulong)(e.Walker?.Count ?? 0));
        }
        foreach (var f in fireballs) { Mix((ulong)f.OwnerId.Value); Mix((ulong)f.Age); MixF(f.Result.Impact.X); MixF(f.Result.Impact.Z); }
        foreach (var item in pickups) { Mix((ulong)item.Id.Value); Mix((ulong)item.Kind); MixF(item.Pos.X); MixF(item.Pos.Z); }
        if (state.LevelCleared) Mix(LevelClearedMark); // only once won, so that a game in play hashes as before there was winning
        // Only while he lacks it, so that a game with both weapons hashes as before a hero could start without one.
        if (!state.HeroControl.HasFireStaff) Mix(NoFireStaffMark);
        return hash.Value;
    }
}
