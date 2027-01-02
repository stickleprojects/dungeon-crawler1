using System;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Core;

public enum DriverOutcome { Done, Rejected, TimedOut, HeroDead, LevelCleared }

/// <summary>
/// Plays the hero by intent ("go there", "attack the nearest enemy", "wait until ...") on top of the
/// command pattern. Each step submits a command, ticks the world until it is finished, and reports how it ended.
/// One tick budget is shared by all steps, so a stuck bot cannot run for ever. No wall-clock, no randomness
/// of its own: the same script on the same world always gives the same result.
/// </summary>
public sealed class Driver
{
    readonly World _world;
    readonly int _tickLimit;

    public Driver(World world, int tickLimit)
    {
        _world = world;
        _tickLimit = tickLimit;
    }

    public int TicksUsed { get; private set; }
    public string LastReason { get; private set; } = "";

    public DriverOutcome Select(WeaponKind weapon) => Issue(new SelectWeapon(weapon), _ => true);

    public DriverOutcome GoTo(Vec3 target) =>
        Issue(new MoveTo(target), w => w.HeroControl.Order != CommandOrder.Move);

    public DriverOutcome Attack(EntityId enemyId) =>
        Issue(new Attack(enemyId), w => w.HeroControl.Order != CommandOrder.Attack);

    /// <summary>Attack the closest living enemy (by ground distance) and carry on until it is dead or the order ends.</summary>
    public DriverOutcome AttackNearest()
    {
        var hero = _world.Hero.Pos;
        var target = _world.Entities
            .Where(e => e.IsEnemy && e.IsAlive)
            .OrderBy(e => e.Pos.GroundDistanceTo(hero)).ThenBy(e => e.Id)
            .FirstOrDefault();
        if (target is null) { LastReason = "no living enemy"; return DriverOutcome.Rejected; }
        return Attack(target.Id);
    }

    /// <summary>Open the first chest (in map order) that is still closed; call again for the next one.</summary>
    public DriverOutcome OpenChest()
    {
        var chest = _world.Entities.FirstOrDefault(e => e.LooksLikeClosedChest);
        if (chest is null) { LastReason = "no closed chest"; return DriverOutcome.Rejected; }
        return Issue(new OpenChest(chest.Id), w => w.HeroControl.Order != CommandOrder.OpenChest);
    }

    public DriverOutcome WaitTicks(int ticks)
    {
        int end = TicksUsed + ticks;
        return Run(_ => TicksUsed >= end);
    }

    /// <summary>Tick until the condition holds. Does not stop when the game ends (won or lost), so a bot can wait for that too.</summary>
    public DriverOutcome WaitUntil(Func<World, bool> condition) => Run(condition, stopAtEnd: false);

    DriverOutcome Issue(Command command, Func<World, bool> finished)
    {
        if (_world.Outcome == WorldOutcome.LevelCleared) { LastReason = "level cleared"; return DriverOutcome.LevelCleared; }
        if (_world.Outcome == WorldOutcome.HeroDead) { LastReason = "hero is dead"; return DriverOutcome.HeroDead; }
        var result = _world.Submit(command);
        if (!result.Accepted) { LastReason = result.Reason; return DriverOutcome.Rejected; }
        if (command is SelectWeapon) return DriverOutcome.Done;
        return Run(finished);
    }

    /// <param name="stopAtEnd">End with how the game ended. A win is reported even when it is what finished the step.</param>
    DriverOutcome Run(Func<World, bool> finished, bool stopAtEnd = true)
    {
        if (finished(_world)) return DriverOutcome.Done;
        while (TicksUsed < _tickLimit)
        {
            _world.Tick();
            TicksUsed++;
            if (stopAtEnd && _world.Outcome == WorldOutcome.LevelCleared) return DriverOutcome.LevelCleared;
            if (finished(_world)) return DriverOutcome.Done;
            if (stopAtEnd && !_world.Hero.IsAlive) return DriverOutcome.HeroDead;
        }
        return DriverOutcome.TimedOut;
    }
}
