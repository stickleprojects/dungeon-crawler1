using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Entities;

namespace BalanceCheck;

/// <summary>Counts the fighting of one game: what the hero did with his weapons and what was done to him.</summary>
public sealed class CombatTally(GameFigures figures, HitPointLedger ledger, RoomLookup rooms, Func<EntityId, string> startRoomOf)
{
    /// <summary>After a blow he counts as under attack this long (1 s).</summary>
    const int UnderAttackTicks = GameConfig.TickRate;
    /// <summary>A monster that hurt him this long before he died was attacking him at his death (3 s).</summary>
    const int DeathAttackWindowTicks = 3 * GameConfig.TickRate;

    const string WarnedBlowsHeading = "warned blows, a game";
    const string HeroActivityWhenHitHeading = "blows taken, by what he was doing";

    readonly Dictionary<EntityId, bool> _walkedSinceWarning = new();
    readonly Dictionary<EntityId, int> _lastHitTickByMonster = new();
    Vec3? _previousHeroPosition;

    public void RecordCommand(Command command, CommandResult result)
    {
        if (!result.Accepted || command is not MoveTo) return;
        foreach (var id in _walkedSinceWarning.Where(warning => !warning.Value).Select(warning => warning.Key).ToList())
        {
            _walkedSinceWarning[id] = true;
            figures.Increase(WarnedBlowsHeading, "warnings followed by a walk order");
        }
    }

    public void RecordTick(World world, IReadOnlyList<WorldEvent> events)
    {
        const string attacks = "his attacks, a game";
        var hero = world.Hero;
        var control = world.HeroControl;
        bool moved = _previousHeroPosition.HasValue && !_previousHeroPosition.Value.Equals(hero.Pos);
        _previousHeroPosition = hero.Pos;
        bool fireball = false, ballUnhit = false;
        EntityKind? lastAttacker = null;
        void CountMiss()
        {
            if (ballUnhit) figures.Increase(attacks, "fireballs that hurt nothing");
            ballUnhit = false;
        }

        foreach (var happened in events)
            switch (happened.Kind)
            {
                case EventKind.MeleeSwing:
                    fireball = false;
                    figures.Increase(attacks, "sword swings");
                    break;
                case EventKind.CastStarted: figures.Increase(attacks, "fireballs wound up"); break;
                case EventKind.CastCancelled: figures.Increase(attacks, "wind-ups cancelled by walking"); break;
                case EventKind.InstantCastThrown: figures.Increase(attacks, "instant casts"); break;
                case EventKind.FireballHitWall when happened.EntityId == hero.Id:
                    figures.Increase(attacks, "fireballs that hit a wall");
                    figures.Increase(attacks, "fireballs that hurt nothing");
                    break;
                case EventKind.FireballLanded:
                    CountMiss();
                    fireball = ballUnhit = happened.EntityId == hero.Id;
                    break;
                case EventKind.EnemyWindUp:
                    _walkedSinceWarning[happened.EntityId] = false;
                    figures.Increase(WarnedBlowsHeading, "warnings given");
                    break;
                case EventKind.EntityDamaged:
                    var victim = world.Entities.First(entity => entity.Id == happened.EntityId);
                    int lost = ledger.ReduceHitPoints(victim, happened.Amount, out _);
                    if (victim.Id == hero.Id)
                    {
                        var attacker = world.Entities.First(entity => entity.Id == happened.OtherId);
                        lastAttacker = attacker.Kind;
                        TallyBlow(world, attacker, lost, moved);
                    }
                    else if (happened.OtherId == hero.Id)
                    {
                        ballUnhit = false;
                        figures.Increase("hit points dealt, by weapon", fireball ? "fireball" : "sword", lost);
                    }
                    break;
                case EventKind.EntityDied when happened.OtherId == hero.Id && happened.EntityId != hero.Id:
                    figures.Increase("kills", TypeTables.Entity(world.Entities.First(entity => entity.Id == happened.EntityId).Kind).Name);
                    break;
            }
        CountMiss();
        if (!hero.IsAlive && lastAttacker.HasValue) figures.Increase("death: the killing blow", TypeTables.Entity(lastAttacker.Value).Name);

        RemoveFinishedWarnings(world);
        bool underAttack = _lastHitTickByMonster.Values.Any(tick => world.TickCount - tick <= UnderAttackTicks);
        if (underAttack && !moved && !control.IsCasting && control.Cooldown == 0 && hero.IsAlive)
            figures.Increase(HeroActivityWhenHitHeading, "seconds standing ready, not moving, within 1 s of a blow", 1.0 / GameConfig.TickRate);
    }

    public void RecordOutcome(World world)
    {
        if (world.Hero.IsAlive) return;
        const string section = "death: monsters that hurt him in the last 3 s";
        foreach (var (id, _) in _lastHitTickByMonster.Where(hit => world.TickCount - hit.Value <= DeathAttackWindowTicks))
            figures.Increase(section, TypeTables.Entity(world.Entities.First(entity => entity.Id == id).Kind).Name);
    }

    void TallyBlow(World world, Entity attacker, int lost, bool moved)
    {
        var hero = world.Hero;
        var control = world.HeroControl;
        _lastHitTickByMonster[attacker.Id] = world.TickCount;
        figures.Increase("hit points taken, by monster", TypeTables.Entity(attacker.Kind).Name, lost);
        figures.Increase("hit points taken: the room he was in, from a monster that started in",
            $"{rooms.AreaLabelAt(hero.Pos)} from {startRoomOf(attacker.Id)}", lost);
        string doing = control.IsCasting ? "winding up a fireball"
            : moved ? "walking"
            : control.Cooldown > 0 ? "standing between swings or throws"
            : "standing ready";
        figures.Increase(HeroActivityWhenHitHeading, doing);
        if (_walkedSinceWarning.TryGetValue(attacker.Id, out bool walked))
            figures.Increase(WarnedBlowsHeading, walked ? "warned blows that landed after a walk order" : "warned blows that landed with no walk order");
    }

    /// <summary>A warning is over once its monster has left the wind-up and has no ball in the air.</summary>
    void RemoveFinishedWarnings(World world)
    {
        foreach (var id in _walkedSinceWarning.Keys.ToList())
        {
            var brain = world.Entities.First(entity => entity.Id == id).Brain!;
            if (brain.State != BrainState.WindUp && world.Fireballs.All(ball => ball.OwnerId != id)) _walkedSinceWarning.Remove(id);
        }
    }
}
