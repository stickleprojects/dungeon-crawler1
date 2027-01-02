using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Bots;

/// <summary>What a player knows of his own hero at once, with no reaction time: it is his own doing.</summary>
public sealed record Self(
    int Tick, Vec3 Pos, int Hp, int MaxHp, WeaponKind Weapon, bool HasFireStaff, bool HasInstantCast,
    CommandOrder Order, EntityId? OrderTargetId, int Cooldown, bool Casting);
