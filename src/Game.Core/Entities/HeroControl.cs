using Game.Core.Combat;

namespace Game.Core.Entities;

public enum CommandOrder { None, Move, Attack, OpenChest, InstantCast }

/// <summary>What the player has told the hero to do, the weapons he carries and uses, and the time until the next blow or shot.</summary>
public sealed class HeroControl(bool hasFireStaff = true)
{
    /// <summary>The <see cref="OrderTargetId"/> of an order that is aimed at no entity.</summary>
    public const int NoTarget = -1;

    public WeaponKind Weapon { get; private set; }
    /// <summary>He has the fire staff; without it the only weapon is the sword.</summary>
    public bool HasFireStaff { get; private set; } = hasFireStaff;
    public CommandOrder Order { get; private set; }
    public int OrderTargetId { get; private set; } = NoTarget;
    public Vec3? OrderPoint { get; private set; }
    public int Cooldown { get; private set; }

    /// <summary>Ticks until the ball of the fireball being wound up leaves; 0 when none is.</summary>
    public int CastTicks { get; private set; }
    /// <summary>The enemy that cast is thrown at, or <see cref="NoTarget"/> for a point on the floor.</summary>
    public int CastTargetId { get; private set; } = NoTarget;
    public Vec3? CastPoint { get; private set; }
    public bool IsCasting => CastTicks > 0;

    /// <summary>Whether he can take this weapon in hand.</summary>
    public bool Carries(WeaponKind weapon) => weapon == WeaponKind.Melee || HasFireStaff;

    /// <summary>He picks up the fire staff; the weapon in hand stays. False when he had it already.</summary>
    internal bool TakeFireStaff()
    {
        if (HasFireStaff) return false;
        HasFireStaff = true;
        return true;
    }

    /// <summary>A waiting attack was meant for the other weapon, so a change of weapon drops it. A cast already wound up goes on.
    /// True when an attack was dropped: the walk towards it is the caller's to stop.</summary>
    internal bool Select(WeaponKind weapon)
    {
        bool drops = weapon != Weapon && Order is CommandOrder.Attack or CommandOrder.InstantCast;
        if (drops) ClearOrder();
        Weapon = weapon;
        return drops;
    }

    internal void OrderMove() => Give(CommandOrder.Move, NoTarget, null);
    internal void OrderAttack(int enemyId) => Give(CommandOrder.Attack, enemyId, null);
    internal void OrderAttackAt(Vec3 point) => Give(CommandOrder.Attack, NoTarget, point);
    internal void OrderInstantCast(int enemyId) => Give(CommandOrder.InstantCast, enemyId, null);
    internal void OrderOpen(int chestId) => Give(CommandOrder.OpenChest, chestId, null);
    internal void ClearOrder() => Give(CommandOrder.None, NoTarget, null);

    internal void StartCooldown(int ticks) => Cooldown = ticks;

    /// <summary>The wait between casts runs from here, the start of the wind-up.</summary>
    internal void StartCast(int targetId, Vec3? point, int windUpTicks, int cooldownTicks)
    {
        CastTargetId = targetId;
        CastPoint = point;
        CastTicks = windUpTicks;
        Cooldown = cooldownTicks;
    }

    /// <summary>One tick of the wind-up; true on the tick the ball is to leave.</summary>
    internal bool WindUp() => IsCasting && --CastTicks == 0;

    /// <summary>No ball, and no wait for the next one. False when nothing was being wound up.</summary>
    internal bool CancelCast()
    {
        if (!IsCasting) return false;
        CastTicks = 0;
        Cooldown = 0;
        return true;
    }

    internal void CoolDown()
    {
        if (Cooldown > 0) Cooldown--;
    }

    void Give(CommandOrder order, int targetId, Vec3? point)
    {
        Order = order;
        OrderTargetId = targetId;
        OrderPoint = point;
    }
}
