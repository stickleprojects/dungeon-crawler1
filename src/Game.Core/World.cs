using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Core.Maps;
using Game.Core.Movement;

namespace Game.Core;

/// <summary>Everything needed to build a world. Entity ids: hero 0, then the chests in order (from 1), then the enemies in order.</summary>
public sealed record WorldSetup(TileMap Map, ulong Seed, Vec3 HeroStart, IEnumerable<EnemyPlacement> Enemies, IEnumerable<Vec3> Chests, Balance Balance);

/// <summary>An enemy of one type at a place on the ground. The height it stands or floats at comes from its type.</summary>
public readonly record struct EnemyPlacement(EntityKind Kind, Vec3 Pos);

/// <summary>
/// The whole simulation. Fixed timestep (one <see cref="Tick"/> is 1/30 s), seeded randomness, no clock.
/// The client sends commands with <see cref="Submit"/>, calls <see cref="Tick"/> at the fixed rate,
/// reads the state, and drains <see cref="DrainEvents"/>.
/// </summary>
public sealed class World
{
    readonly Rng _rng;
    readonly List<Entity> _entities = new();
    readonly List<Fireball> _fireballs = new();
    readonly FloorPickups _pickups = new();
    readonly List<WorldEvent> _events = new();

    /// <summary>Some enemy in the world is solid.</summary>
    bool _hasSolid;

    /// <summary>One per enemy type in the world, since each keeps its own room from walls.</summary>
    readonly Dictionary<EntityKind, EnemySpacing> _spacing = new();

    /// <summary>The map as the hero finds it: what he cannot enter is a wall to his feet, though not to his eyes or his shots.</summary>
    readonly TileMap _heroGround;

    public TileMap Map { get; }
    /// <summary>The seed its randomness comes from; with the same setup it plays the same.</summary>
    public ulong Seed { get; }
    /// <summary>How many enemies it started with, disguised ones included.</summary>
    public int EnemyCount => _entities.Count(e => TypeTables.IsEnemy(e.Kind));
    /// <summary>The numbers this world is played with.</summary>
    public Balance Balance { get; }
    public int TickCount { get; private set; }
    public Entity Hero => _entities[0];
    /// <summary>The hero's orders, weapon and cooldown.</summary>
    public HeroControl HeroControl => Hero.Control ?? throw new InvalidOperationException($"entity {Hero.Id} ({Hero.Kind}) has no hero control");
    public IReadOnlyList<Entity> Entities => _entities;
    public IReadOnlyList<Fireball> Fireballs => _fireballs;
    /// <summary>What lies on the floor for the hero to walk over.</summary>
    public IReadOnlyList<Pickup> Pickups => _pickups.Items;
    /// <summary>Test aid for the stress run (not a rule): damage is reported as usual but nobody loses hit points, so a long run keeps the same enemies alive.</summary>
    public bool Immortal { get; set; }

    public World(WorldSetup setup)
    {
        Map = setup.Map;
        Balance = setup.Balance;
        _heroGround = GroundOf(EntityKind.Hero);
        Seed = setup.Seed;
        _rng = new Rng(setup.Seed);
        AddHero(setup.HeroStart);
        foreach (var chest in setup.Chests) AddChest(chest);
        foreach (var enemy in setup.Enemies) AddEnemy(enemy.Kind, enemy.Pos);
    }

    void AddHero(Vec3 start)
    {
        var hero = new Entity(_entities.Count, EntityKind.Hero, start, Balance.MaxHpOf(EntityKind.Hero))
        {
            Control = new HeroControl(),
            Walker = new PathWalker(),
        };
        hero.Loadout.Put(EquipSlot.Light, TypeTables.TorchItem); // carried from the start, put away
        _entities.Add(hero);
    }

    void AddChest(Vec3 pos) =>
        _entities.Add(new Entity(_entities.Count, EntityKind.Chest, pos, Balance.MaxHpOf(EntityKind.Chest)) { Openable = new Openable() });

    EnemySpacing SpacingFor(EntityKind kind) => _spacing[kind];

    void AddEnemy(EntityKind kind, Vec3 pos)
    {
        _spacing.TryAdd(kind, new EnemySpacing(GroundOf(kind), Balance.EnemyOf(kind).WallClearance));
        _hasSolid |= Balance.EnemyOf(kind).Solid;
        var feet = new Vec3(pos.X, Balance.EnemyOf(kind).FloatHeight, pos.Z);
        _entities.Add(new Entity(_entities.Count, kind, feet, Balance.MaxHpOf(kind))
        {
            Brain = new Brain(),
            Walker = new PathWalker(),
        });
    }

    /// <summary>The map as this kind of entity finds it underfoot.</summary>
    TileMap GroundOf(EntityKind kind) => Map.For(Balance.HindrancesOf(kind));

    /// <summary>How far it gets in one tick at this speed from where it stands, slowed by the tile it is on.</summary>
    float StepOf(Entity e, float speed) => speed * GameConfig.TickSeconds * (1f - GroundOf(e.Kind).HindranceAt(e.Pos.TileX, e.Pos.TileZ));

    /// <summary>Puts an item (a <see cref="TypeTables"/> id, or <see cref="TypeTables.NoItem"/>) in an equipment slot. False if the entity or item is unknown or the item does not fit the slot.</summary>
    public bool Equip(int entityId, EquipSlot slot, int itemId)
    {
        var e = Find(entityId);
        if (e == null) return false;
        if (itemId != TypeTables.NoItem && TypeTables.Item(itemId)?.Slot != slot) return false;
        e.Loadout.Put(slot, itemId);
        return true;
    }

    public List<WorldEvent> DrainEvents()
    {
        var copy = new List<WorldEvent>(_events);
        _events.Clear();
        return copy;
    }

    // ---- commands ----

    public CommandResult Submit(Command command)
    {
        switch (command)
        {
            case SelectWeapon sw:
                // Instant: a walk or a wind-up goes on (so you can swap weapon while running). A change of weapon drops a
                // waiting attack, and he stops on his way to it.
                if (HeroControl.Select(sw.Weapon)) WalkerOf(Hero).Stop();
                return CommandResult.Ok;
            case ToggleTorch: return SubmitToggleTorch();
            case MoveTo mt: return SubmitMove(mt);
            case Attack at: return SubmitAttack(at);
            case OpenChest oc: return SubmitOpenChest(oc);
            default: return CommandResult.Reject("unknown command");
        }
    }

    /// <summary>Instant: the current order goes on.</summary>
    CommandResult SubmitToggleTorch()
    {
        if (!Hero.IsAlive) return CommandResult.Reject("hero is dead");
        if (Hero.Loadout[EquipSlot.Light] == TypeTables.NoItem) return CommandResult.Reject("no torch");
        Hero.Loadout.ToggleTorch();
        return CommandResult.Ok;
    }

    CommandResult SubmitMove(MoveTo mt)
    {
        if (!Hero.IsAlive) return CommandResult.Reject("hero is dead");
        int tx = mt.Target.TileX, tz = mt.Target.TileZ;
        if (!_heroGround.IsFloor(tx, tz)) return CommandResult.Reject("target is not floor");
        var path = Pathfinder.FindPath(_heroGround, (Hero.Pos.TileX, Hero.Pos.TileZ), (tx, tz));
        if (!path.Found) return CommandResult.Reject("no path");
        ClearOrder(Hero);
        CancelCast();
        HeroControl.OrderMove();
        var wps = path.Waypoints.ToList();
        var end = new Vec3(mt.Target.X, 0f, mt.Target.Z);
        if (wps.Count == 0) wps.Add(end); else wps[^1] = end;
        WalkerOf(Hero).Follow(wps, tx, tz);
        return CommandResult.Ok;
    }

    CommandResult SubmitAttack(Attack at)
    {
        if (!Hero.IsAlive) return CommandResult.Reject("hero is dead");
        if (at.TargetId.HasValue)
        {
            var t = Find(at.TargetId.Value);
            if (t is null || !t.IsEnemy) return CommandResult.Reject("not an enemy");
            if (!t.IsAlive) return CommandResult.Reject("already dead");
            if (!InAttackRange(t.Pos) && !CanGetInRange(t.Pos)) return CommandResult.Reject("no path");
            ClearOrder(Hero);
            if (HeroControl.Weapon != WeaponKind.Fireball) CancelCast(); // a release while winding up waits its turn
            HeroControl.OrderAttack(at.TargetId.Value);
            return CommandResult.Ok;
        }
        var p = at.TargetPoint!.Value;
        if (HeroControl.Weapon != WeaponKind.Fireball) return CommandResult.Reject("melee needs a target");
        if (!Map.InBounds(p.TileX, p.TileZ)) return CommandResult.Reject("outside the map");
        if (!InAttackRange(p) && !CanGetInRange(p)) return CommandResult.Reject("no path");
        ClearOrder(Hero);
        HeroControl.OrderAttackAt(new Vec3(p.X, 0f, p.Z));
        return CommandResult.Ok;
    }

    CommandResult SubmitOpenChest(OpenChest oc)
    {
        if (!Hero.IsAlive) return CommandResult.Reject("hero is dead");
        var c = Find(oc.ChestId);
        if (c is null || !c.LooksLikeChest) return CommandResult.Reject("not a chest");
        if (c.IsOpened) return CommandResult.Reject("already open");
        if (!InReach(Hero.Pos, c.Pos, Balance.Hero.ChestRange) && !CanReach(c.Pos)) return CommandResult.Reject("no path");
        ClearOrder(Hero);
        CancelCast();
        HeroControl.OrderOpen(oc.ChestId);
        return CommandResult.Ok;
    }

    /// <summary>For the client's aiming: where a fireball fired now at this point would land or hit.</summary>
    public FireballResult PreviewFireball(Vec3 target)
    {
        var to = new Vec3(target.X, target.Y, target.Z);
        float d = Hero.Pos.GroundDistanceTo(to);
        var from = new Vec3(Hero.Pos.X, GameConfig.FireballLaunchHeight, Hero.Pos.Z);
        return FireballTrace.Trace(Map, from, to, GameConfig.FireballApex(d));
    }

    // ---- the tick ----

    public void Tick()
    {
        TickCount++;
        foreach (var e in _entities)
        {
            e.Control?.CoolDown();
            e.Brain?.CoolDown();
        }
        TickHero();
        TickEnemies();
        TickFireballs();
        TakePickups(); // after every blow, so one that hurts him while he stands on an item counts
    }

    void TickHero()
    {
        var h = Hero;
        var control = HeroControl;
        if (!h.IsAlive) { ClearOrder(h); CancelCast(); return; }
        if (control.IsCasting) { TickCast(h); return; } // he stands and winds up; an order waits
        switch (control.Order)
        {
            case CommandOrder.Move:
                Follow(h, Balance.Hero.Speed);
                if (!h.IsMoving) ClearOrder(h);
                break;

            case CommandOrder.OpenChest:
            {
                var c = Find(control.OrderTargetId);
                if (c == null || !c.LooksLikeClosedChest) { ClearOrder(h); break; }
                if (InReach(h.Pos, c.Pos, Balance.Hero.ChestRange))
                {
                    if (c.IsDisguised) Wake(c);
                    else
                    {
                        c.Openable!.Open();
                        GiveReward(c, h.Id);
                    }
                    ClearOrder(h);
                }
                else Chase(h, c.Pos);
                break;
            }

            case CommandOrder.Attack:
                TickAttack(h);
                break;
        }
    }

    void TickAttack(Entity h)
    {
        var control = HeroControl;
        Vec3 aim;
        if (control.OrderTargetId >= 0)
        {
            var t = Find(control.OrderTargetId);
            if (t is null || !t.IsAlive) { ClearOrder(h); return; }
            aim = t.Pos;
        }
        else
        {
            if (control.Weapon != WeaponKind.Fireball) { ClearOrder(h); return; }
            aim = control.OrderPoint!.Value;
        }

        if (!InAttackRange(aim))
        {
            var spot = SpotToAttackFrom(aim);
            if (spot.HasValue) Chase(h, spot.Value);
            else ClearOrder(h);
            return;
        }

        WalkerOf(h).Stop(); // stand and act
        h.Face(aim);
        if (control.Cooldown > 0) return;

        if (control.Weapon == WeaponKind.Melee)
        {
            var t = Find(control.OrderTargetId)!;
            Emit(EventKind.MeleeSwing, h.Id, t.Id, t.Pos, 0);
            Damage(t, Balance.Sword.DamageMin + _rng.NextInt(0, Balance.Sword.DamageSpread), h.Id);
            control.StartCooldown(Balance.Sword.CooldownTicks);
        }
        else StartCast(h);
    }

    void CancelCast()
    {
        if (HeroControl.CancelCast()) Emit(EventKind.CastCancelled, Hero.Id, -1, Hero.Pos, 0);
    }

    /// <summary>One order, one ball: the order is used up as the wind-up starts.</summary>
    void StartCast(Entity h)
    {
        var control = HeroControl;
        var fireball = Balance.Fireball;
        control.StartCast(control.OrderTargetId, control.OrderPoint, fireball.WindUpTicks, fireball.CooldownTicks);
        ClearOrder(h);
        Emit(EventKind.CastStarted, h.Id, control.CastTargetId, h.Pos, 0);
    }

    /// <summary>He turns with his target and throws at where it stands when the wind-up ends, dead by then or not.</summary>
    void TickCast(Entity h)
    {
        var control = HeroControl;
        var target = Find(control.CastTargetId);
        var at = target?.Pos ?? control.CastPoint!.Value;
        h.Face(at);
        if (!control.WindUp()) return;
        float height = target == null ? 0f : at.Y + Balance.EnemyOf(target.Kind).AimHeight;
        var fireball = Balance.Fireball;
        Launch(h, GameConfig.FireballLaunchHeight, new Vec3(at.X, height, at.Z), fireball.Speed, fireball.Splash, fireball.DamageMin, fireball.DamageSpread);
    }

    void Launch(Entity thrower, float launchHeight, Vec3 target, float speed, float splash, int damageMin, int damageSpread)
    {
        var from = new Vec3(thrower.Pos.X, launchHeight, thrower.Pos.Z);
        float apex = GameConfig.FireballApex(from.GroundDistanceTo(target));
        var result = FireballTrace.Trace(Map, from, target, apex);
        int duration = Math.Max(1, (int)MathF.Ceiling(result.GroundLength * result.S / speed * GameConfig.TickRate));
        _fireballs.Add(new Fireball
        {
            OwnerId = thrower.Id, Splash = splash, DamageMin = damageMin, DamageSpread = damageSpread,
            Start = from, Target = target, Apex = apex, Result = result, Duration = duration,
        });
        Emit(EventKind.FireballLaunched, thrower.Id, -1, from, 0);
    }

    void TickFireballs()
    {
        for (int i = _fireballs.Count - 1; i >= 0; i--)
        {
            var f = _fireballs[i];
            f.Age++;
            if (f.Age < f.Duration) continue;
            _fireballs.RemoveAt(i);
            if (f.Result.Outcome == FireballOutcome.HitWall)
            {
                Emit(EventKind.FireballHitWall, f.OwnerId, -1, f.Result.Impact, 0);
                continue;
            }
            Emit(EventKind.FireballLanded, f.OwnerId, -1, f.Result.Impact, 0);
            Splash(f);
        }
    }

    /// <summary>The hero's ball hurts the enemies round the impact, disguised ones too; an enemy's hurts only the hero.</summary>
    void Splash(Fireball f)
    {
        bool fromHero = f.OwnerId == Hero.Id;
        foreach (var e in _entities.ToArray())
            if ((fromHero ? TypeTables.IsEnemy(e.Kind) : e == Hero) && e.IsAlive && e.Pos.GroundDistanceTo(f.Result.Impact) <= f.Splash)
                Damage(e, f.DamageMin + _rng.NextInt(0, f.DamageSpread), f.OwnerId);
    }

    /// <summary>Living enemies act in rank order (front first), each keeping its distance from those ahead; then leftover overlap is pushed out.</summary>
    void TickEnemies()
    {
        WakeAmbushers();
        var ranked = RankedEnemies();
        var ahead = new List<Neighbour>(ranked.Count);
        foreach (var b in ranked)
        {
            if (!b.IsAlive) continue; // a burst earlier in this tick can have killed it
            TickEnemy(b, ahead);
            if (b.IsAlive) ahead.Add(NeighbourOf(b));
        }
        ranked.RemoveAll(e => !e.IsAlive);
        PushApart(ranked);
    }

    /// <summary>A disguised one is no enemy yet, so it is neither ranked nor in anything's way; it only watches for the hero.</summary>
    void WakeAmbushers()
    {
        if (!Hero.IsAlive) return;
        foreach (var e in _entities)
            if (e.IsDisguised && Notices(e, Balance.EnemyOf(e.Kind))) Wake(e);
    }

    /// <summary>The hero is near enough and no wall, however low, hides him. Only for one not yet awake: a chase does not end out of sight.</summary>
    bool Notices(Entity e, EnemyType type) => InReach(e.Pos, Hero.Pos, type.AggroRange);

    void Wake(Entity e)
    {
        var brain = BrainOf(e);
        brain.Become(BrainState.Waking);
        brain.StartCooldown(HopOf(e, Balance.EnemyOf(e.Kind)).WakeTicks);
        e.Face(Hero.Pos);
        Emit(EventKind.EnemyWoke, e.Id, Hero.Id, e.Pos, 0);
    }

    static HopGait HopOf(Entity e, EnemyType type) => type.Hop ?? throw new InvalidOperationException($"enemy {e.Kind} has no hop");

    List<Entity> RankedEnemies()
    {
        var ranked = new List<(EnemyRank Rank, Entity Enemy)>();
        foreach (var e in _entities)
            if (e.IsEnemy && e.IsAlive) ranked.Add((new EnemyRank(BrainOf(e).State, PathLeft(e), e.Id), e));
        ranked.Sort((a, b) => a.Rank.CompareTo(b.Rank));
        return ranked.ConvertAll(r => r.Enemy);
    }

    /// <summary>How far an approaching enemy still has to walk; one with no path yet is last. Attacking and idle ones are not walking.</summary>
    static float PathLeft(Entity e)
    {
        if (BrainOf(e).State != BrainState.Approach) return 0f;
        if (!e.IsMoving) return float.MaxValue;
        return WalkerOf(e).LengthLeft(e.Pos);
    }

    void PushApart(List<Entity> ranked)
    {
        var placed = new List<Neighbour>(ranked.Count);
        foreach (var b in ranked)
        {
            var type = Balance.EnemyOf(b.Kind);
            var to = SpacingFor(b.Kind).Push(b.Id, b.Pos, type.Spacing, StepOf(b, SpeedOf(b, type)), placed);
            if (!BlockedBySolid(b, b.Pos, to)) MoveEnemy(b, to);
            placed.Add(NeighbourOf(b));
        }
    }

    Neighbour NeighbourOf(Entity e)
    {
        var type = Balance.EnemyOf(e.Kind);
        return new Neighbour(e.Pos, type.Spacing, type.Solid);
    }

    /// <summary>True if the move would take this enemy, or a solid one, into the room of another (<see cref="EnemySpacing.BreaksSolidRule"/>).</summary>
    bool BlockedBySolid(Entity mover, Vec3 from, Vec3 to)
    {
        if (!_hasSolid) return false; // the usual case: no search over every pair
        var moving = NeighbourOf(mover) with { Pos = from };
        foreach (var other in _entities)
            if (other != mover && other.IsEnemy && other.IsAlive && EnemySpacing.BreaksSolidRule(moving, to, NeighbourOf(other))) return true;
        return false;
    }

    /// <summary>Moves an enemy off its path (a slide or push); a new tile makes it plan again next tick, so no step crosses a wall.</summary>
    static void MoveEnemy(Entity e, Vec3 to)
    {
        bool newTile = to.TileX != e.Pos.TileX || to.TileZ != e.Pos.TileZ;
        e.PlaceAt(to);
        if (newTile) WalkerOf(e).ReplanNow();
    }

    /// <summary>One approach step along the path, kept clear of the enemies ahead.</summary>
    void Approach(Entity b, EnemyType type, Vec3 target, IReadOnlyList<Neighbour> ahead)
    {
        if (!Plan(b, target)) return;
        var walker = WalkerOf(b);
        var from = b.Pos;
        float speed = SpeedOf(b, type);
        float step = StepOf(b, speed);
        int pathIndex = walker.Index;
        var waypoint = walker.IsMoving ? walker.Next : target;
        var aim = BodyLineClear(GroundOf(b.Kind), from, target, type.WallClearance) ? target : waypoint;
        Follow(b, speed);
        var to = b.Pos;
        var kept = SpacingFor(b.Kind).Step(b.Id, from, to, aim, type.Spacing, step, ahead);
        if (BlockedBySolid(b, from, kept)) kept = from;
        if (kept == to) return;
        b.PlaceAt(from);
        walker.RewindTo(pathIndex);
        MoveEnemy(b, kept);
    }

    /// <summary>The straight line is free of walls (to this body) on both sides of it, not only at its centre.</summary>
    static bool BodyLineClear(TileMap ground, Vec3 a, Vec3 b, float clearance)
    {
        float dx = b.X - a.X, dz = b.Z - a.Z;
        float length = MathF.Sqrt(dx * dx + dz * dz);
        if (length <= 0f) return true;
        float sideX = -dz / length * clearance, sideZ = dx / length * clearance;
        return ground.LineClear(a.X + sideX, a.Z + sideZ, b.X + sideX, b.Z + sideZ) && ground.LineClear(a.X - sideX, a.Z - sideZ, b.X - sideX, b.Z - sideZ);
    }

    void TickEnemy(Entity e, IReadOnlyList<Neighbour> ahead)
    {
        var type = Balance.EnemyOf(e.Kind);
        switch (type.Behaviour)
        {
            case EnemyBehaviour.Melee: TickMeleeEnemy(e, type, ahead); break;
            case EnemyBehaviour.WindUp: TickWindUpEnemy(e, type, ahead); break;
            case EnemyBehaviour.KeepDistance: TickThrowingEnemy(e, type, ahead); break;
            case EnemyBehaviour.Ambush: TickAmbusher(e, type, ahead); break;
            case EnemyBehaviour.Burst: TickBurster(e, type, ahead); break;
            case EnemyBehaviour.HomeGround: TickHomeDweller(e, type, ahead); break;
            default: throw new InvalidOperationException($"enemy {e.Kind} has unknown behaviour {type.Behaviour}");
        }
    }

    void TickMeleeEnemy(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var hero = Hero;
        var brain = BrainOf(e);
        if (!hero.IsAlive) { brain.Become(BrainState.Idle); return; }

        switch (brain.State)
        {
            case BrainState.Idle:
                if (Notices(e, type)) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                if (InReach(e.Pos, hero.Pos, type.AttackRange)) { brain.Become(BrainState.Attack); break; }
                Approach(e, type, hero.Pos, ahead);
                break;
            case BrainState.Attack:
                if (!InReach(e.Pos, hero.Pos, type.LeashRange)) { brain.Become(BrainState.Approach); break; }
                e.Face(hero.Pos);
                if (brain.Cooldown == 0)
                {
                    int dmg = type.DamageMin + _rng.NextInt(0, type.DamageSpread);
                    Emit(EventKind.EnemyAttack, e.Id, hero.Id, hero.Pos, dmg);
                    Damage(hero, dmg, e.Id);
                    brain.StartCooldown(type.AttackCooldown);
                }
                break;
        }
    }

    /// <summary>The attack cooldown runs from the start of the wind-up, so it also times the blow.</summary>
    void TickWindUpEnemy(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var hero = Hero;
        var brain = BrainOf(e);
        if (!hero.IsAlive) { brain.Become(BrainState.Idle); return; }

        switch (brain.State)
        {
            case BrainState.Idle:
                if (Notices(e, type)) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                CloseAndBite(e, type, ahead);
                break;
            case BrainState.WindUp:
                if (brain.Cooldown > type.AttackCooldown - type.WindUpTicks) break;
                Strike(e, type);
                brain.Become(BrainState.Recover);
                break;
            case BrainState.Recover:
                if (brain.Cooldown == 0) brain.Become(BrainState.Approach);
                break;
        }
    }

    /// <summary>Walks up to the hero and, in reach with its cooldown over, winds up.</summary>
    void CloseAndBite(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        if (!InReach(e.Pos, Hero.Pos, type.AttackRange)) Approach(e, type, Hero.Pos, ahead);
        else if (BrainOf(e).Cooldown == 0) StartWindUp(e, type);
    }

    // ---- home ground ----

    /// <summary>
    /// A <see cref="TickWindUpEnemy"/> with a home: badly hurt, it makes for its refuge and heals there until whole. On the way it
    /// bites only a hero who has cut it off; at the refuge, any hero in reach.
    /// </summary>
    void TickHomeDweller(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var home = HomeOf(e, type);
        var brain = BrainOf(e);
        SeekOrLeaveRefuge(e, home);
        if (brain.Refuge.HasValue) HealAtHome(e, home);
        bool fleeing = brain.Refuge.HasValue && Hero.IsAlive && !CutOff(e, type, brain.Refuge.Value);
        // It does not stand out a bite's cooldown where it is, as one with no home does.
        if (fleeing && brain.State == BrainState.Recover) brain.Become(BrainState.Approach);
        if (!fleeing || brain.State != BrainState.Approach)
        {
            TickWindUpEnemy(e, type, ahead);
            return;
        }
        var refuge = brain.Refuge!.Value;
        bool there = e.Pos.TileX == refuge.TileX && e.Pos.TileZ == refuge.TileZ;
        if (!there) Approach(e, type, refuge, ahead);
        else if (e.Pos.GroundDistanceTo(refuge) > GameConfig.RefugeArriveRadius) Settle(e, type, refuge);
        else
        {
            WalkerOf(e).Stop();
            e.Face(Hero.Pos);
            if (brain.Cooldown == 0 && InReach(e.Pos, Hero.Pos, type.AttackRange)) StartWindUp(e, type);
        }
    }

    /// <summary>The last step, to the middle of the refuge tile: a path ends once it is in the tile. It stays in the tile, so crosses no wall.</summary>
    void Settle(Entity e, EnemyType type, Vec3 spot)
    {
        WalkerOf(e).Stop();
        e.Face(spot);
        float distance = e.Pos.GroundDistanceTo(spot);
        float k = MathF.Min(1f, StepOf(e, SpeedOf(e, type)) / distance);
        var to = new Vec3(e.Pos.X + (spot.X - e.Pos.X) * k, e.Pos.Y, e.Pos.Z + (spot.Z - e.Pos.Z) * k);
        if (!BlockedBySolid(e, e.Pos, to)) e.PlaceAt(to);
    }

    static HomeGround HomeOf(Entity e, EnemyType type) => type.Home ?? throw new InvalidOperationException($"enemy {e.Kind} has no home ground");

    /// <summary>An awake one below its retreat share of hit points picks a refuge; a whole one leaves it.</summary>
    void SeekOrLeaveRefuge(Entity e, HomeGround home)
    {
        var brain = BrainOf(e);
        if (e.Hp >= e.MaxHp) brain.TakeRefuge(null);
        else if (brain.Refuge == null && brain.State != BrainState.Idle && e.Hp * 100 < e.MaxHp * home.RetreatPercent)
            brain.TakeRefuge(RefugeFor(e, home));
    }

    void HealAtHome(Entity e, HomeGround home)
    {
        if (TickCount % home.HealIntervalTicks == 0 && IsOnHome(e, home)) e.Heal(1);
    }

    bool IsOnHome(Entity e, HomeGround home) => Map.TerrainAt(e.Pos.TileX, e.Pos.TileZ) == home.Terrain;

    /// <summary>The hero is in its way: in reach, and nearer to the refuge than it is.</summary>
    bool CutOff(Entity e, EnemyType type, Vec3 refuge) =>
        InReach(e.Pos, Hero.Pos, type.AttackRange) && Hero.Pos.GroundDistanceTo(refuge) < e.Pos.GroundDistanceTo(refuge);

    /// <summary>
    /// The nearest tile of its home terrain that it has a path to and no other enemy has taken, one with no tile round it (corners
    /// too) that the hero can stand on before any other: out of a sword's way. Null when there is none.
    /// </summary>
    Vec3? RefugeFor(Entity e, HomeGround home)
    {
        var ground = GroundOf(e.Kind);
        var spots =
            from x in Enumerable.Range(0, Map.Width)
            from z in Enumerable.Range(0, Map.Depth)
            where Map.TerrainAt(x, z) == home.Terrain && ground.IsFloor(x, z)
            let spot = new Vec3(x + TileMap.TileCentre, 0f, z + TileMap.TileCentre)
            where !Taken(e, spot)
            orderby BesideHeroGround(x, z), e.Pos.GroundDistanceTo(spot), x, z
            select spot;
        foreach (var spot in spots)
            if (Pathfinder.FindPath(ground, (e.Pos.TileX, e.Pos.TileZ), (spot.TileX, spot.TileZ)).Found) return spot;
        return null;
    }

    bool BesideHeroGround(int x, int z)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (_heroGround.IsFloor(x + dx, z + dz)) return true;
        return false;
    }

    /// <summary>Another enemy rests there, or is making for it: going there too, it would be stopped short.</summary>
    bool Taken(Entity seeker, Vec3 spot)
    {
        float room = Balance.EnemyOf(seeker.Kind).Spacing;
        foreach (var other in _entities)
        {
            if (other == seeker || !other.IsEnemy || !other.IsAlive) continue;
            var claimed = BrainOf(other).Refuge ?? (other.IsMoving ? null : other.Pos);
            if (claimed.HasValue && claimed.Value.GroundDistanceTo(spot) < room) return true;
        }
        return false;
    }

    /// <summary>Its speed where it stands: a home dweller is faster at home.</summary>
    float SpeedOf(Entity e, EnemyType type) => type.Home != null && IsOnHome(e, type.Home) ? type.Home.Speed : type.Speed;

    /// <summary>It stops and fixes its facing; from now on it does not turn.</summary>
    void StartWindUp(Entity e, EnemyType type)
    {
        WalkerOf(e).Stop();
        e.Face(Hero.Pos);
        BrainOf(e).Become(BrainState.WindUp);
        BrainOf(e).StartCooldown(type.AttackCooldown);
        Emit(EventKind.EnemyWindUp, e.Id, Hero.Id, e.Pos, 0);
    }

    /// <summary>Hurts the hero only if he is still in reach and in front.</summary>
    void Strike(Entity e, EnemyType type)
    {
        var hero = Hero;
        if (!InReach(e.Pos, hero.Pos, type.AttackRange) || !e.IsFacing(hero.Pos, type.StrikeHalfAngle)) return;
        Damage(hero, type.DamageMin + _rng.NextInt(0, type.DamageSpread), e.Id);
    }

    /// <summary>The attack cooldown runs from the start of the gather. It goes on moving while the cooldown runs.</summary>
    void TickThrowingEnemy(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var hero = Hero;
        var brain = BrainOf(e);
        var ball = type.Ball ?? throw new InvalidOperationException($"enemy {e.Kind} has nothing to throw");
        if (!hero.IsAlive) { brain.Become(BrainState.Idle); return; }

        switch (brain.State)
        {
            case BrainState.Idle:
                if (Notices(e, type)) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                if (brain.Cooldown == 0 && HasShot(e, type, ball)) StartWindUp(e, type);
                else KeepDistance(e, type, ball, ahead);
                break;
            case BrainState.WindUp:
                e.Face(hero.Pos);
                if (brain.Cooldown > type.AttackCooldown - type.WindUpTicks) break;
                // At the spot where the hero stands now: the ball does not follow him.
                Launch(e, ball.LaunchHeight, new Vec3(hero.Pos.X, 0f, hero.Pos.Z), ball.Speed, ball.Splash, type.DamageMin, type.DamageSpread);
                brain.Become(BrainState.Approach);
                break;
        }
    }

    /// <summary>The hero is in range and no wall would stop a ball thrown at him now.</summary>
    bool HasShot(Entity e, EnemyType type, ThrownBall ball)
    {
        float d = e.Pos.GroundDistanceTo(Hero.Pos);
        if (d > type.AttackRange) return false;
        var from = new Vec3(e.Pos.X, ball.LaunchHeight, e.Pos.Z);
        var to = new Vec3(Hero.Pos.X, 0f, Hero.Pos.Z);
        return FireballTrace.Trace(Map, from, to, GameConfig.FireballApex(d)).Outcome != FireballOutcome.HitWall;
    }

    /// <summary>Comes closer to a hero who is far off or behind a wall, backs away from a near one, and else stays.</summary>
    void KeepDistance(Entity e, EnemyType type, ThrownBall ball, IReadOnlyList<Neighbour> ahead)
    {
        var hero = Hero.Pos;
        bool inSight = Map.LineClear(e.Pos.X, e.Pos.Z, hero.X, hero.Z);
        float d = e.Pos.GroundDistanceTo(hero);
        if (!inSight || d > ball.KeepFar) Approach(e, type, hero, ahead);
        else
        {
            WalkerOf(e).Stop();
            if (d < ball.KeepNear) BackAway(e, type, hero, ahead);
        }
        if (inSight) e.Face(hero);
    }

    /// <summary>One step straight away from the threat, sliding along a wall; in a corner it stays.</summary>
    void BackAway(Entity e, EnemyType type, Vec3 threat, IReadOnlyList<Neighbour> ahead)
    {
        var from = e.Pos;
        float d = from.GroundDistanceTo(threat);
        if (d <= 0f) return; // on the same point there is no way to call "away"
        float awayX = (from.X - threat.X) / d, awayZ = (from.Z - threat.Z) / d;
        float step = StepOf(e, type.Speed);
        var spacing = SpacingFor(e.Kind);
        var wanted = spacing.Clear(from, new Vec3(from.X + awayX * step, from.Y, from.Z + awayZ * step));
        var kept = spacing.Step(e.Id, from, wanted, new Vec3(from.X + awayX, from.Y, from.Z + awayZ), type.Spacing, step, ahead);
        if (!BlockedBySolid(e, from, kept)) MoveEnemy(e, kept);
    }

    /// <summary>Awake, it never sleeps again. It gapes only with its feet on the ground, and goes on hopping after him between bites.</summary>
    void TickAmbusher(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var brain = BrainOf(e);
        var gait = HopOf(e, type);
        bool grounded = brain.HopTick == 0 || brain.HopTick >= gait.AirTicks;

        switch (brain.State)
        {
            case BrainState.Waking:
                if (brain.Cooldown == 0) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                if (grounded && (!Hero.IsAlive || InReach(e.Pos, Hero.Pos, type.AttackRange)))
                {
                    brain.SetHopTick(0);
                    if (!Hero.IsAlive) { WalkerOf(e).Stop(); break; }
                    e.Face(Hero.Pos);
                    if (brain.Cooldown == 0) StartWindUp(e, type);
                    else WalkerOf(e).Stop();
                }
                else Hop(e, type, gait, ahead);
                break;
            case BrainState.WindUp:
                if (brain.Cooldown > type.AttackCooldown - type.WindUpTicks) { e.Face(Hero.Pos); break; }
                Strike(e, type);
                brain.Become(BrainState.Approach);
                break;
        }
    }

    /// <summary>One tick of a hop: forward and along its arc while in the air (only along the arc once in reach), then still.</summary>
    void Hop(Entity e, EnemyType type, HopGait gait, IReadOnlyList<Neighbour> ahead)
    {
        var brain = BrainOf(e);
        int tick = brain.HopTick;
        float height = 0f;
        if (tick < gait.AirTicks)
        {
            if (Hero.IsAlive && !InReach(e.Pos, Hero.Pos, type.AttackRange)) Approach(e, type, Hero.Pos, ahead);
            height = gait.Height * MathF.Max(0f, MathF.Sin(MathF.PI * (tick + 1) / gait.AirTicks));
        }
        SetHeight(e, height);
        brain.SetHopTick((tick + 1) % (gait.AirTicks + gait.RestTicks));
    }

    static void SetHeight(Entity e, float height) => e.PlaceAt(new Vec3(e.Pos.X, height, e.Pos.Z));

    /// <summary>Its fuse, once lit, runs out whatever the hero does; it stands still meanwhile, so he can leave it behind.</summary>
    void TickBurster(Entity e, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        var hero = Hero;
        var brain = BrainOf(e);

        switch (brain.State)
        {
            case BrainState.Idle:
                if (hero.IsAlive && Notices(e, type)) brain.Become(BrainState.Approach);
                break;
            case BrainState.Approach:
                if (!hero.IsAlive) brain.Become(BrainState.Idle);
                else if (InReach(e.Pos, hero.Pos, type.AttackRange)) StartWindUp(e, type);
                else Approach(e, type, hero.Pos, ahead);
                break;
            case BrainState.WindUp:
                if (brain.Cooldown > 0) break;
                if (!Immortal) { Die(e, e.Id); break; }
                Explode(e, type); // the stress run keeps its enemies, so this one lives to burst again
                brain.Become(BrainState.Approach);
                break;
        }
    }

    /// <summary>
    /// Hurts the hero and every other enemy (disguised ones too) within reach of the blast that no wall shields. One it kills that
    /// also bursts does so at once, so bursts chain.
    /// </summary>
    void Explode(Entity burster, EnemyType type)
    {
        var at = new Vec3(burster.Pos.X, burster.Pos.Y + type.AimHeight, burster.Pos.Z);
        Emit(EventKind.Burst, burster.Id, -1, at, 0);
        foreach (var e in _entities.ToArray())
            if ((e == Hero || TypeTables.IsEnemy(e.Kind)) && e != burster && e.IsAlive && InReach(burster.Pos, e.Pos, type.BurstRadius))
                Damage(e, type.DamageMin + _rng.NextInt(0, type.DamageSpread), burster.Id);
    }

    // ---- damage ----

    void Damage(Entity e, int amount, int sourceId)
    {
        if (!e.IsAlive) return;
        if (e.IsDisguised) Wake(e);
        else if (e.IsEnemy && e.Brain?.State == BrainState.Idle && Balance.EnemyOf(e.Kind).WakesWhenHurt) e.Brain.Become(BrainState.Approach);
        if (Immortal) { e.MarkHit(TickCount); Emit(EventKind.EntityDamaged, e.Id, sourceId, e.Pos, amount); return; }
        e.LoseHp(amount);
        e.MarkHit(TickCount);
        Emit(EventKind.EntityDamaged, e.Id, sourceId, e.Pos, amount);
        if (e.Hp <= 0) Die(e, sourceId);
    }

    /// <summary>Also how a burster goes when its fuse runs out: no blow is reported, only the death.</summary>
    void Die(Entity e, int sourceId)
    {
        e.LoseHp(e.Hp);
        e.MarkHit(TickCount); // the corpse's fade counts from here
        e.Brain?.Become(BrainState.Dead);
        e.Walker?.Stop();
        Emit(EventKind.EntityDied, e.Id, sourceId, e.Pos, 0);
        if (!TypeTables.IsEnemy(e.Kind)) return;
        var type = Balance.EnemyOf(e.Kind);
        if (type.Behaviour == EnemyBehaviour.Ambush) LeaveChest(e, sourceId);
        if (type.Behaviour == EnemyBehaviour.Burst) Explode(e, type);
    }

    /// <summary>A dead ambusher drops where it is and lies open: its reward is the one a chest gives.</summary>
    void LeaveChest(Entity e, int sourceId)
    {
        SetHeight(e, 0f);
        GiveReward(e, sourceId);
    }

    // ---- chest rewards and floor items ----

    /// <summary>What opening a chest gives: an item on the floor beside it, for the hero to fetch.</summary>
    void GiveReward(Entity chest, int openerId)
    {
        Emit(EventKind.ChestOpened, chest.Id, openerId, chest.Pos, 0);
        var spot = DropSpot.For(_heroGround, chest.Pos, Hero.Pos, GameConfig.PickupRange, HoldsSomething);
        var pickup = _pickups.Drop(PickupKind.HealingPotion, spot);
        Emit(EventKind.PickupDropped, chest.Id, pickup.Id, pickup.Pos, 0);
    }

    /// <summary>A tile with a chest (or what passes for one) or an item already on it.</summary>
    bool HoldsSomething(int tileX, int tileZ) =>
        _pickups.IsOn(tileX, tileZ) || _entities.Any(e => e.LooksLikeChest && e.Pos.TileX == tileX && e.Pos.TileZ == tileZ);

    void TakePickups()
    {
        if (Hero.IsAlive) _pickups.TakeWithin(Hero.Pos, GameConfig.PickupRange, TryTake);
    }

    /// <summary>False leaves it lying: a healing potion is not wasted on a hero at full health.</summary>
    bool TryTake(Pickup pickup)
    {
        switch (pickup.Kind)
        {
            case PickupKind.HealingPotion:
                if (Hero.Hp >= Hero.MaxHp) return false;
                int healed = Hero.Heal(Balance.HealingPotion.Heal);
                Emit(EventKind.PickupTaken, Hero.Id, pickup.Id, pickup.Pos, healed);
                return true;
            default:
                throw new InvalidOperationException($"item {pickup.Id} has unknown kind {pickup.Kind}");
        }
    }

    // ---- movement ----

    bool InAttackRange(Vec3 p) => HeroControl.Weapon == WeaponKind.Melee
        ? InReach(Hero.Pos, p, Balance.Sword.Range)
        : Hero.Pos.GroundDistanceTo(p) <= Balance.Fireball.Range;

    /// <summary>Close enough for a touch-range action, and no wall in between.</summary>
    bool InReach(Vec3 a, Vec3 b, float range) =>
        a.GroundDistanceTo(b) <= range && Map.LineClear(a.X, a.Z, b.X, b.Z);

    /// <summary>Where the hero walks to for a blow or a shot at the target; null when nowhere he can walk to is in range.</summary>
    Vec3? SpotToAttackFrom(Vec3 target) => _heroGround == Map
        ? target // no tile is blocked, so there is nothing to stand beside
        : StandingSpot.Toward(Map, _heroGround, Hero.Pos, target, HeroControl.Weapon == WeaponKind.Melee ? Balance.Sword.Range : Balance.Fireball.Range);

    bool CanGetInRange(Vec3 target)
    {
        var spot = SpotToAttackFrom(target);
        return spot.HasValue && CanReach(spot.Value);
    }

    bool CanReach(Vec3 p) =>
        _heroGround.IsFloor(p.TileX, p.TileZ) && Pathfinder.FindPath(_heroGround, (Hero.Pos.TileX, Hero.Pos.TileZ), (p.TileX, p.TileZ)).Found;

    /// <summary>Walk towards a moving or fixed target.</summary>
    void Chase(Entity e, Vec3 target)
    {
        if (Plan(e, target)) Follow(e, Balance.Hero.Speed);
    }

    /// <summary>Re-plans the path when due (the target's tile changed, or the interval passed). False if there is no path.</summary>
    bool Plan(Entity e, Vec3 target)
    {
        int gx = target.TileX, gz = target.TileZ;
        var walker = WalkerOf(e);
        if (!walker.IsPlanDue(gx, gz, whileMoving: e.IsEnemy)) return true;
        var p = Pathfinder.FindPath(GroundOf(e.Kind), (e.Pos.TileX, e.Pos.TileZ), (gx, gz));
        walker.WaitToReplan(GameConfig.RepathInterval);
        if (!p.Found)
        {
            walker.FailToReach(gx, gz);
            if (e.Control != null) ClearOrder(e);
            return false;
        }
        walker.Follow(p.Waypoints.ToList(), gx, gz);
        return true;
    }

    static void ClearOrder(Entity e)
    {
        e.Control?.ClearOrder();
        e.Walker?.Stop();
    }

    void Follow(Entity e, float speed)
    {
        var walker = WalkerOf(e);
        float step = StepOf(e, speed);
        while (walker.IsMoving && step > 0f)
        {
            var wp = walker.Next;
            var target = new Vec3(wp.X, e.Pos.Y, wp.Z);
            float d = e.Pos.GroundDistanceTo(target);
            e.Face(target);
            if (d <= step)
            {
                e.PlaceAt(target); step -= d; walker.Advance();
            }
            else
            {
                float k = step / d;
                e.PlaceAt(new Vec3(e.Pos.X + (target.X - e.Pos.X) * k, e.Pos.Y, e.Pos.Z + (target.Z - e.Pos.Z) * k));
                step = 0f;
            }
        }
    }

    static Brain BrainOf(Entity e) => e.Brain ?? throw new InvalidOperationException($"entity {e.Id} ({e.Kind}) has no brain");

    static PathWalker WalkerOf(Entity e) => e.Walker ?? throw new InvalidOperationException($"entity {e.Id} ({e.Kind}) does not walk");

    Entity? Find(int id) => id >= 0 && id < _entities.Count ? _entities[id] : null;

    void Emit(EventKind kind, int entityId, int otherId, Vec3 pos, int amount) =>
        _events.Add(new WorldEvent(TickCount, kind, entityId, otherId, pos, amount));

    // ---- determinism check ----

    /// <summary>A hash of the whole state, for the determinism test and for spotting desyncs.</summary>
    public ulong StateHash()
    {
        var hash = new Fnv1a();
        void Mix(ulong v) => hash.Mix(v);
        void MixF(float f) => hash.Mix(f);

        Mix((ulong)TickCount); Mix(_rng.State);
        // Every entity mixes the same fields in the same order; a part it lacks mixes that part's empty value.
        foreach (var e in _entities)
        {
            var control = e.Control;
            Mix((ulong)e.Id); Mix((ulong)e.Kind); Mix((ulong)e.Hp); Mix((ulong)e.Cooldown);
            MixF(e.Pos.X); MixF(e.Pos.Y); MixF(e.Pos.Z); MixF(e.Facing);
            Mix((ulong)(e.Brain?.State ?? BrainState.Idle)); Mix((ulong)(e.Brain?.HopTick ?? 0));
            Mix((ulong)(control?.Order ?? CommandOrder.None));
            Mix((ulong)((control?.OrderTargetId ?? HeroControl.NoTarget) + 1));
            Mix((ulong)(control?.Weapon ?? default));
            Mix((ulong)(control?.CastTicks ?? 0)); Mix((ulong)((control?.CastTargetId ?? HeroControl.NoTarget) + 1));
            MixF(control?.CastPoint?.X ?? 0f); MixF(control?.CastPoint?.Z ?? 0f);
            Mix(e.Loadout.TorchLit ? 1UL : 0UL);
            foreach (var item in e.Loadout.Items) Mix((ulong)item);
            // Only when there is one, so that worlds without home dwellers hash as before.
            if (e.Brain?.Refuge is Vec3 refuge) { MixF(refuge.X); MixF(refuge.Z); }
            Mix(e.IsOpened ? 1UL : 0UL); Mix((ulong)(e.Walker?.Index ?? 0)); Mix((ulong)(e.Walker?.Count ?? 0));
        }
        foreach (var f in _fireballs) { Mix((ulong)f.OwnerId); Mix((ulong)f.Age); MixF(f.Result.Impact.X); MixF(f.Result.Impact.Z); }
        foreach (var item in _pickups.Items) { Mix((ulong)item.Id); Mix((ulong)item.Kind); MixF(item.Pos.X); MixF(item.Pos.Z); }
        return hash.Value;
    }
}
