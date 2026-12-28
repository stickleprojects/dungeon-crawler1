using System.Linq;
using Game.Core;
using Game.Core.Entities;

namespace Game.Bots;

/// <summary>The one place a bot reads a world's entities: it turns them into what a player would see, and no more.</summary>
public static class Eyes
{
    public static Self SelfOf(World world)
    {
        var hero = world.Hero;
        var control = world.HeroControl;
        return new Self(world.TickCount, hero.Pos, hero.Hp, hero.MaxHp, control.Weapon, control.HasFireStaff, hero.Loadout.HasInstantCast,
            control.Order, control.OrderTargetId, control.Cooldown, control.IsCasting);
    }

    public static Sighting Look(World world)
    {
        var from = world.Hero.Pos;
        var shown = world.Entities.Where(e => e != world.Hero && ScreenView.Shows(from, e.Pos)).ToList();
        var monsters = shown.Where(e => e.IsEnemy && e.IsAlive)
            .Select(e => new SeenMonster(e.Id, e.Kind, e.Pos, e.Facing, e.Brain!.State == BrainState.WindUp, e.Brain.State == BrainState.Idle))
            .ToList();
        var chests = shown.Where(e => e.LooksLikeChest).Select(e => new SeenChest(e.Id, e.Pos, e.IsOpened)).ToList();
        var balls = world.Fireballs.Where(f => f.OwnerId != world.Hero.Id && ScreenView.Shows(from, f.Position))
            .Select(f => new SeenBall(f.OwnerId, f.Result.Impact, f.Splash))
            .ToList();
        var potions = world.Pickups.Select(p => p.Pos).Where(pos => ScreenView.Shows(from, pos)).ToList();
        return new Sighting(from, monsters, chests, balls, potions);
    }
}
