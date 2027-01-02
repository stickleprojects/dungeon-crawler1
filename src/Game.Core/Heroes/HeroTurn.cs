using System;
using Game.Core.Combat;
using Game.Core.Enemies;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Heroes;

/// <summary>The hero's part of a tick: carrying out his order.</summary>
internal sealed class HeroTurn(
    WorldState state, EventLog events, HeroReach reach, HeroCast cast, Walking walking, Damage damage, Awareness awareness, ChestRewards rewards)
{
    public void Tick()
    {
        var h = state.Hero;
        var control = state.HeroControl;
        if (!state.HeroInPlay) { h.DropOrder(); cast.Cancel(); return; }
        if (control.IsCasting) { cast.Tick(h); return; } // he stands and winds up; an order waits
        switch (control.Order)
        {
            case CommandOrder.Move:
                walking.Follow(h, state.Balance.Hero.Speed);
                if (!h.IsMoving) h.DropOrder();
                break;

            case CommandOrder.OpenChest:
                {
                    var c = state.Find(control.OrderTargetId!.Value);
                    if (c == null || !c.LooksLikeClosedChest) { h.DropOrder(); break; }
                    if (state.Map.InReach(h.Pos, c.Pos, state.Balance.Hero.ChestRange))
                    {
                        if (c.IsDisguised) awareness.Wake(c);
                        else
                        {
                            c.Openable!.Open();
                            rewards.Give(c, h.Id);
                            if (c.Openable.IsGoal) Win(c, h);
                        }
                        h.DropOrder();
                    }
                    else walking.Chase(h, c.Pos);
                    break;
                }

            case CommandOrder.Attack:
            case CommandOrder.InstantCast:
                Attack(h);
                break;

            case CommandOrder.None:
                break;

            default:
                throw new InvalidOperationException($"hero {h.Id} has unknown order {control.Order}");
        }
    }

    void Win(Entity chest, Entity hero)
    {
        state.ClearLevel();
        events.Emit(EventKind.LevelCleared, chest.Id, hero.Id, chest.Pos, 0);
    }

    void Attack(Entity h)
    {
        var control = state.HeroControl;
        Vec3 aim;
        if (control.OrderTargetId.HasValue)
        {
            var t = state.Find(control.OrderTargetId.Value);
            if (t is null || !t.IsAlive) { h.DropOrder(); return; }
            aim = t.Pos;
        }
        else
        {
            if (control.Weapon != WeaponKind.Fireball) { h.DropOrder(); return; }
            aim = control.OrderPoint!.Value;
        }

        // Only the sword walks to its target: a ball aimed too far is thrown from here and falls short.
        if (control.Weapon == WeaponKind.Melee && !reach.InSwordRange(aim))
        {
            var spot = reach.SpotToStrikeFrom(aim);
            if (spot.HasValue) walking.Chase(h, spot.Value);
            else h.DropOrder();
            return;
        }

        WorldState.WalkerOf(h).Stop(); // stand and act
        h.Face(aim);
        if (control.Cooldown > 0) return;

        if (control.Weapon == WeaponKind.Melee)
        {
            var t = state.Find(control.OrderTargetId!.Value)!;
            events.Emit(EventKind.MeleeSwing, h.Id, t.Id, t.Pos, 0);
            damage.Deal(t, state.Balance.Sword.DamageMin + state.Rng.NextInt(0, state.Balance.Sword.DamageSpread), h.Id);
            control.StartCooldown(state.Balance.Sword.CooldownTicks);
        }
        else if (control.Order == CommandOrder.InstantCast) cast.ThrowAtOnce(h);
        else cast.Start(h);
    }
}
