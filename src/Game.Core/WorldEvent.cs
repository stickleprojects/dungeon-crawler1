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
}

/// <summary>Something the client may want to show (a sound, a flash, an animation).</summary>
public readonly record struct WorldEvent(int Tick, EventKind Kind, int EntityId, int OtherId, Vec3 Pos, int Amount);
