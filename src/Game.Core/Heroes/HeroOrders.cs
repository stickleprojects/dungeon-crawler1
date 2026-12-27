using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core.Heroes;

/// <summary>Takes the player's commands: checks each one and gives the hero his order.</summary>
internal sealed class HeroOrders(WorldState state, Footing footing, HeroReach reach, HeroCast cast)
{
    /// <summary>Why an order is refused once the game has ended.</summary>
    CommandResult Over() => CommandResult.Reject(state.Outcome == WorldOutcome.LevelCleared ? "level cleared" : "hero is dead");

    /// <summary>
    /// Instant: a walk or a wind-up goes on (so you can swap weapon while running). A change of weapon drops a
    /// waiting attack, and he stops on his way to it.
    /// </summary>
    public CommandResult SelectWeapon(SelectWeapon command)
    {
        if (!state.HeroControl.Carries(command.Weapon)) return CommandResult.Reject("no fire staff");
        if (state.HeroControl.Select(command.Weapon)) WorldState.WalkerOf(state.Hero).Stop();
        return CommandResult.Ok;
    }

    /// <summary>Instant: the current order goes on.</summary>
    public CommandResult ToggleTorch()
    {
        var hero = state.Hero;
        if (!state.HeroInPlay) return Over();
        if (hero.Loadout[EquipSlot.Light] == TypeTables.NoItem) return CommandResult.Reject("no torch");
        hero.Loadout.ToggleTorch();
        return CommandResult.Ok;
    }

    public CommandResult Move(MoveTo mt)
    {
        var hero = state.Hero;
        if (!state.HeroInPlay) return Over();
        int tx = mt.Target.TileX, tz = mt.Target.TileZ;
        if (!footing.HeroGround.IsFloor(tx, tz)) return CommandResult.Reject("target is not floor");
        var path = Pathfinder.FindPath(footing.HeroGround, (hero.Pos.TileX, hero.Pos.TileZ), (tx, tz));
        if (!path.Found) return CommandResult.Reject("no path");
        hero.DropOrder();
        cast.Cancel();
        state.HeroControl.OrderMove();
        var wps = path.Waypoints.ToList();
        var end = new Vec3(mt.Target.X, 0f, mt.Target.Z);
        if (wps.Count == 0) wps.Add(end); else wps[^1] = end;
        WorldState.WalkerOf(hero).Follow(wps, tx, tz);
        return CommandResult.Ok;
    }

    public CommandResult Attack(Attack at)
    {
        var hero = state.Hero;
        var control = state.HeroControl;
        if (!state.HeroInPlay) return Over();
        if (at.TargetId.HasValue)
        {
            var refusal = RefusalToAttack(at.TargetId.Value);
            if (refusal.HasValue) return refusal.Value;
            hero.DropOrder();
            if (control.Weapon != WeaponKind.Fireball) cast.Cancel(); // a release while winding up waits its turn
            control.OrderAttack(at.TargetId.Value);
            return CommandResult.Ok;
        }
        var p = at.TargetPoint!.Value;
        if (control.Weapon != WeaponKind.Fireball) return CommandResult.Reject("melee needs a target");
        if (!state.Map.InBounds(p.TileX, p.TileZ)) return CommandResult.Reject("outside the map");
        if (!reach.InAttackRange(p) && !reach.CanGetInRange(p)) return CommandResult.Reject("no path");
        hero.DropOrder();
        control.OrderAttackAt(new Vec3(p.X, 0f, p.Z));
        return CommandResult.Ok;
    }

    /// <summary>Like a released aim it leaves a wind-up to finish and waits its turn.</summary>
    public CommandResult InstantCast(InstantCast command)
    {
        var hero = state.Hero;
        if (!state.HeroInPlay) return Over();
        if (!hero.Loadout.HasInstantCast) return CommandResult.Reject("no instant cast");
        if (state.HeroControl.Weapon != WeaponKind.Fireball) return CommandResult.Reject("instant cast needs the fire staff chosen");
        var refusal = RefusalToAttack(command.TargetId);
        if (refusal.HasValue) return refusal.Value;
        hero.DropOrder();
        state.HeroControl.OrderInstantCast(command.TargetId);
        return CommandResult.Ok;
    }

    /// <summary>Why this is no enemy the hero can go for; null when he can.</summary>
    CommandResult? RefusalToAttack(int targetId)
    {
        var t = state.Find(targetId);
        if (t is null || !t.IsEnemy) return CommandResult.Reject("not an enemy");
        if (!t.IsAlive) return CommandResult.Reject("already dead");
        if (!reach.InAttackRange(t.Pos) && !reach.CanGetInRange(t.Pos)) return CommandResult.Reject("no path");
        return null;
    }

    public CommandResult OpenChest(OpenChest oc)
    {
        var hero = state.Hero;
        if (!state.HeroInPlay) return Over();
        var c = state.Find(oc.ChestId);
        if (c is null || !c.LooksLikeChest) return CommandResult.Reject("not a chest");
        if (c.IsOpened) return CommandResult.Reject("already open");
        if (!state.Map.InReach(hero.Pos, c.Pos, state.Balance.Hero.ChestRange) && !reach.CanReach(c.Pos)) return CommandResult.Reject("no path");
        hero.DropOrder();
        cast.Cancel();
        state.HeroControl.OrderOpen(oc.ChestId);
        return CommandResult.Ok;
    }
}
