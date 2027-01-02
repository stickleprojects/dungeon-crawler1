using Game.Core.Movement;

namespace Game.Core.Entities;

public enum EntityKind { Hero, Banshee, Chest, HollowWarden, CinderShade, GnashingCoffer, EmberWisp, SlagCrawler }

/// <summary>
/// One thing in the world. It holds what everything has (identity, position, facing, health, what it wears); what only some things do
/// is in an optional part that is present or null for the thing's whole life: <see cref="Control"/>, <see cref="Brain"/>,
/// <see cref="Openable"/> and the walking state.
/// </summary>
public sealed class Entity
{
    /// <summary>Below this squared ground distance there is no direction to face (units squared; float noise).</summary>
    const float NoDirectionDistanceSquared = 1e-8f;

    public Entity(int id, EntityKind kind, Vec3 pos, int maxHp)
    {
        Id = id;
        Kind = kind;
        Pos = pos;
        Hp = MaxHp = maxHp;
    }

    public int Id { get; }
    public EntityKind Kind { get; }
    public Vec3 Pos { get; private set; }
    /// <summary>The direction it faces on the ground, in radians: atan2(dx, dz).</summary>
    public float Facing { get; private set; }

    public int Hp { get; private set; }
    public int MaxHp { get; }
    /// <summary>The tick it was last hurt (for the lean-back animation); -1 if never.</summary>
    public int LastHitTick { get; private set; } = -1;

    /// <summary>What is in its equipment slots, and whether its torch is lit.</summary>
    public Loadout Loadout { get; } = new();

    /// <summary>Orders, weapon and cooldown; only the hero has it.</summary>
    public HeroControl? Control { get; init; }
    /// <summary>A monster's own numbers (its stat block); null for anything that is not one.</summary>
    public EnemyType? StatBlock { get; init; }
    /// <summary>State and cooldown of something that acts for itself; null for anything that does not.</summary>
    public Brain? Brain { get; init; }
    /// <summary>Whether it has been opened; null for anything that cannot be.</summary>
    public Openable? Openable { get; init; }
    /// <summary>The path it walks; null for anything that does not move. Core's own: the client reads <see cref="IsMoving"/>.</summary>
    internal PathWalker? Walker { get; init; }

    /// <summary>Whose side it is on comes from its type, not from having a brain.</summary>
    public bool IsEnemy => TypeTables.IsEnemy(Kind) && !IsDisguised;
    /// <summary>An ambusher that has not woken: to the hero it is a chest, not an enemy.</summary>
    public bool IsDisguised => Brain?.State == BrainState.Idle && TypeTables.Entity(Kind).Enemy?.Behaviour == EnemyBehaviour.Ambush;
    /// <summary>A chest, open or shut, or something that passes for one.</summary>
    public bool LooksLikeChest => Openable != null || IsDisguised;
    /// <summary>Something the hero would try to open.</summary>
    public bool LooksLikeClosedChest => LooksLikeChest && !IsOpened;
    public bool IsOpened => Openable != null && Openable.Opened;
    public bool IsMoving => Walker != null && Walker.IsMoving;

    /// <summary>An enemy lives until its brain is dead, something openable cannot die, and anything else lives while it has hit points.</summary>
    public bool IsAlive => Brain != null ? Brain.State != BrainState.Dead : Openable != null || Hp > 0;

    /// <summary>Ticks until it can act again; 0 for anything that never acts.</summary>
    public int Cooldown => Control?.Cooldown ?? Brain?.Cooldown ?? 0;

    internal void PlaceAt(Vec3 pos) => Pos = pos;

    /// <summary>Lifts it to, or sets it down at, this height where it stands.</summary>
    internal void SetHeight(float height) => Pos = new Vec3(Pos.X, height, Pos.Z);

    /// <summary>Drops what it was told to do and stands where it is.</summary>
    internal void DropOrder()
    {
        Control?.ClearOrder();
        Walker?.Stop();
    }

    /// <summary>Turns towards a point on the ground; a point where it stands leaves the facing as it was.</summary>
    internal void Face(Vec3 at)
    {
        float dx = at.X - Pos.X, dz = at.Z - Pos.Z;
        if (dx * dx + dz * dz > NoDirectionDistanceSquared) Facing = DeterministicMath.Atan2(dx, dz);
    }

    /// <summary>Whether a point on the ground lies within <paramref name="halfAngle"/> radians either side of its facing.</summary>
    public bool IsFacing(Vec3 at, float halfAngle)
    {
        float dx = at.X - Pos.X, dz = at.Z - Pos.Z;
        if (dx * dx + dz * dz <= NoDirectionDistanceSquared) return true;
        float turn = System.MathF.IEEERemainder(DeterministicMath.Atan2(dx, dz) - Facing, System.MathF.Tau);
        return System.MathF.Abs(turn) <= halfAngle;
    }

    internal void MarkHit(int tick) => LastHitTick = tick;

    internal void LoseHp(int amount) => Hp = System.Math.Max(0, Hp - amount);

    /// <summary>Gives back hit points, never past <see cref="MaxHp"/>; returns how many it got.</summary>
    internal int Heal(int amount)
    {
        int healed = System.Math.Min(amount, MaxHp - Hp);
        Hp += healed;
        return healed;
    }
}
