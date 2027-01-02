using Game.Core.Entities;
using Game.Core.Items;

namespace Game.Core;

public enum EventKind
{
    MeleeSwing, FireballLaunched, FireballHitWall, FireballLanded,
    EntityDamaged, EntityDied, ChestOpened,
    /// <summary>An enemy's blow that comes without warning.</summary>
    EnemyAttack,
    /// <summary>An enemy starts to raise its weapon; the blow follows after its wind-up ticks.</summary>
    EnemyWindUp,
    /// <summary>Something that passed for a chest shows what it is; it can act after its wake ticks.</summary>
    EnemyWoke,
    /// <summary>An item falls out of a chest. <c>EntityId</c> is the chest; <c>PickupId</c> is the item.</summary>
    PickupDropped,
    /// <summary>The hero takes an item. <c>PickupId</c> is the item, <c>Amount</c> the hit points he got back.</summary>
    PickupTaken,
    /// <summary>An enemy bursts, hurting what is near it. <c>Pos</c> is the middle of the blast.</summary>
    Burst,
    /// <summary>The hero starts to wind up a fireball; it leaves after the fire staff's wind-up ticks unless he moves. <c>OtherId</c> is the target, or null.</summary>
    CastStarted,
    /// <summary>The hero gives up a wind-up: no ball follows.</summary>
    CastCancelled,
    /// <summary>The hero opened the goal chest and has won. <c>EntityId</c> is the chest, <c>OtherId</c> the hero.</summary>
    LevelCleared,
    /// <summary>A chest gave the hero the fire staff he did not have. <c>EntityId</c> is the chest, <c>OtherId</c> the hero.</summary>
    FireStaffFound,
    /// <summary>A chest gave the hero the instant cast he did not have. <c>EntityId</c> is the chest, <c>OtherId</c> the hero.</summary>
    InstantCastFound,
    /// <summary>The hero threw a ball with no wind-up; it follows its <see cref="FireballLaunched"/>. <c>OtherId</c> is the target.</summary>
    InstantCastThrown,
}

/// <summary>Something the client may want to show (a sound, a flash, an animation).</summary>
/// <param name="OtherId">The second entity it involves; null when there is none.</param>
/// <param name="PickupId">The item on the floor it is about; null for an event about none.</param>
public readonly record struct WorldEvent(int Tick, EventKind Kind, EntityId EntityId, EntityId? OtherId, Vec3 Pos, int Amount, PickupId? PickupId = null);
