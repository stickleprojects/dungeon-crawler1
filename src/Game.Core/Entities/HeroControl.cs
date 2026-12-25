using Game.Core.Combat;

namespace Game.Core.Entities;

public enum CommandOrder { None, Move, Attack, OpenChest }

/// <summary>What the player has told the hero to do, the weapon in use and the time until the next blow or shot.</summary>
public sealed class HeroControl
{
    /// <summary>The <see cref="OrderTargetId"/> of an order that is aimed at no entity.</summary>
    public const int NoTarget = -1;

    public WeaponKind Weapon { get; private set; }
    public CommandOrder Order { get; private set; }
    public int OrderTargetId { get; private set; } = NoTarget;
    public Vec3? OrderPoint { get; private set; }
    public int Cooldown { get; private set; }

    internal void Select(WeaponKind weapon) => Weapon = weapon;

    internal void OrderMove() => Give(CommandOrder.Move, NoTarget, null);
    internal void OrderAttack(int enemyId) => Give(CommandOrder.Attack, enemyId, null);
    internal void OrderAttackAt(Vec3 point) => Give(CommandOrder.Attack, NoTarget, point);
    internal void OrderOpen(int chestId) => Give(CommandOrder.OpenChest, chestId, null);
    internal void ClearOrder() => Give(CommandOrder.None, NoTarget, null);

    internal void StartCooldown(int ticks) => Cooldown = ticks;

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
