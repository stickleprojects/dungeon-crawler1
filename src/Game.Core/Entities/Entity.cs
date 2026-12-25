using System.Collections.Generic;
using Game.Core.Combat;

namespace Game.Core.Entities;

public enum EntityKind { Hero, Banshee, Chest }
public enum EnemyState { Idle, Approach, Attack, Dead }
public enum CommandOrder { None, Move, Attack, OpenChest }

/// <summary>One thing in the world. A single class keeps the state easy to hash and to read from the client.</summary>
public sealed class Entity
{
    public int Id { get; init; }
    public EntityKind Kind { get; init; }
    public Vec3 Pos { get; internal set; }
    public int Hp { get; internal set; }
    public int MaxHp { get; init; }
    /// <summary>The direction it faces on the ground, in radians: atan2(dx, dz).</summary>
    public float Facing { get; internal set; }
    public int Cooldown { get; internal set; }
    /// <summary>The tick it was last hurt (for the lean-back animation); -1 if never.</summary>
    public int LastHitTick { get; internal set; } = -1;

    // Hero
    public WeaponKind Weapon { get; internal set; }
    public CommandOrder Order { get; internal set; }
    public int OrderTargetId { get; internal set; } = -1;
    public Vec3? OrderPoint { get; internal set; }

    /// <summary>Item id per <see cref="EquipSlot"/> (<see cref="TypeTables.NoItem"/> = empty). Part of the state hash.</summary>
    public int[] Equipment { get; } = new int[System.Enum.GetValues<EquipSlot>().Length];

    /// <summary>The carried torch is lit (only ever with an item in the <see cref="EquipSlot.Light"/> slot). Part of the state hash.</summary>
    public bool TorchLit { get; internal set; }

    // Banshee
    public EnemyState State { get; internal set; }

    // Chest
    public bool Opened { get; internal set; }

    // Movement along a path
    internal List<Vec3> Path = new();
    internal int PathIndex;
    internal int PathGoalX = int.MinValue, PathGoalZ = int.MinValue;
    internal int RepathIn;

    public bool IsAlive => Kind == EntityKind.Chest || (Kind == EntityKind.Hero ? Hp > 0 : State != EnemyState.Dead);
    public bool IsMoving => PathIndex < Path.Count;
}
