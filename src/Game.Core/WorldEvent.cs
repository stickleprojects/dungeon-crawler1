namespace Game.Core;

public enum EventKind
{
    MeleeSwing, FireballLaunched, FireballHitWall, FireballLanded,
    EntityDamaged, EntityDied, ChestOpened, BansheeAttack,
}

/// <summary>Something the client may want to show (a sound, a flash, an animation).</summary>
public readonly record struct WorldEvent(int Tick, EventKind Kind, int EntityId, int OtherId, Vec3 Pos, int Amount);
