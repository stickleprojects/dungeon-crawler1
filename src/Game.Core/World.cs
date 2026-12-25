using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Movement;

namespace Game.Core;

/// <summary>Everything needed to build a world. Entity ids: hero 0, then the chests in order (from 1), then the banshees.</summary>
public sealed record WorldSetup(TileMap Map, ulong Seed, Vec3 HeroStart, IEnumerable<Vec3> Banshees, IEnumerable<Vec3> Chests);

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
    readonly List<WorldEvent> _events = new();

    readonly EnemySpacing _spacing;

    public TileMap Map { get; }
    public int TickCount { get; private set; }
    public Entity Hero => _entities[0];
    public IReadOnlyList<Entity> Entities => _entities;
    public IReadOnlyList<Fireball> Fireballs => _fireballs;
    /// <summary>Test aid for the stress run (not a rule): damage is reported as usual but nobody loses hit points, so a long run keeps the same enemies alive.</summary>
    public bool Immortal { get; set; }

    public World(WorldSetup setup)
    {
        Map = setup.Map;
        _spacing = new EnemySpacing(Map);
        _rng = new Rng(setup.Seed);
        _entities.Add(new Entity { Id = 0, Kind = EntityKind.Hero, Pos = setup.HeroStart, Hp = TypeTables.Entity(EntityKind.Hero).MaxHp, MaxHp = TypeTables.Entity(EntityKind.Hero).MaxHp });
        Hero.Equipment[(int)EquipSlot.Light] = TypeTables.TorchItem; // carried from the start, put away
        foreach (var chest in setup.Chests)
            _entities.Add(new Entity { Id = _entities.Count, Kind = EntityKind.Chest, Pos = chest, Hp = TypeTables.Entity(EntityKind.Chest).MaxHp, MaxHp = TypeTables.Entity(EntityKind.Chest).MaxHp });
        foreach (var b in setup.Banshees)
            _entities.Add(new Entity
            {
                Id = _entities.Count, Kind = EntityKind.Banshee,
                Pos = new Vec3(b.X, GameConfig.BansheeFloatHeight, b.Z),
                Hp = TypeTables.Entity(EntityKind.Banshee).MaxHp, MaxHp = TypeTables.Entity(EntityKind.Banshee).MaxHp,
            });
    }

    /// <summary>Puts an item (a <see cref="TypeTables"/> id, or <see cref="TypeTables.NoItem"/>) in an equipment slot. False if the entity or item is unknown or the item does not fit the slot.</summary>
    public bool Equip(int entityId, EquipSlot slot, int itemId)
    {
        var e = Find(entityId);
        if (e == null) return false;
        if (itemId != TypeTables.NoItem && TypeTables.Item(itemId)?.Slot != slot) return false;
        e.Equipment[(int)slot] = itemId;
        if (slot == EquipSlot.Light && itemId == TypeTables.NoItem) e.TorchLit = false;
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
                // Instant: it does not replace the current order (so you can swap weapon while running).
                Hero.Weapon = sw.Weapon;
                return CommandResult.Ok;
            case ToggleTorch: return SubmitToggleTorch();
            case MoveTo mt: return SubmitMove(mt);
            case Attack at: return SubmitAttack(at);
            case OpenChest oc: return SubmitOpenChest(oc);
            default: return CommandResult.Reject("unknown command");
        }
    }

    /// <summary>Instant, like a weapon swap: the current order goes on.</summary>
    CommandResult SubmitToggleTorch()
    {
        if (!Hero.IsAlive) return CommandResult.Reject("hero is dead");
        if (Hero.Equipment[(int)EquipSlot.Light] == TypeTables.NoItem) return CommandResult.Reject("no torch");
        Hero.TorchLit = !Hero.TorchLit;
        return CommandResult.Ok;
    }

    CommandResult SubmitMove(MoveTo mt)
    {
        if (!Hero.IsAlive) return CommandResult.Reject("hero is dead");
        int tx = mt.Target.TileX, tz = mt.Target.TileZ;
        if (!Map.IsFloor(tx, tz)) return CommandResult.Reject("target is not floor");
        var path = Pathfinder.FindPath(Map, (Hero.Pos.TileX, Hero.Pos.TileZ), (tx, tz));
        if (!path.Found) return CommandResult.Reject("no path");
        ClearOrder(Hero);
        Hero.Order = CommandOrder.Move;
        var wps = path.Waypoints.ToList();
        var end = new Vec3(mt.Target.X, 0f, mt.Target.Z);
        if (wps.Count == 0) wps.Add(end); else wps[^1] = end;
        SetPath(Hero, wps, tx, tz);
        return CommandResult.Ok;
    }

    CommandResult SubmitAttack(Attack at)
    {
        if (!Hero.IsAlive) return CommandResult.Reject("hero is dead");
        if (at.TargetId.HasValue)
        {
            var t = Find(at.TargetId.Value);
            if (t is null || t.Kind != EntityKind.Banshee) return CommandResult.Reject("not an enemy");
            if (!t.IsAlive) return CommandResult.Reject("already dead");
            if (!InAttackRange(t.Pos) && !CanReach(t.Pos)) return CommandResult.Reject("no path");
            ClearOrder(Hero);
            Hero.Order = CommandOrder.Attack;
            Hero.OrderTargetId = at.TargetId.Value;
            return CommandResult.Ok;
        }
        var p = at.TargetPoint!.Value;
        if (Hero.Weapon != WeaponKind.Fireball) return CommandResult.Reject("melee needs a target");
        if (!Map.InBounds(p.TileX, p.TileZ)) return CommandResult.Reject("outside the map");
        if (!InAttackRange(p) && !CanReach(p)) return CommandResult.Reject("no path");
        ClearOrder(Hero);
        Hero.Order = CommandOrder.Attack;
        Hero.OrderTargetId = -1;
        Hero.OrderPoint = new Vec3(p.X, 0f, p.Z);
        return CommandResult.Ok;
    }

    CommandResult SubmitOpenChest(OpenChest oc)
    {
        if (!Hero.IsAlive) return CommandResult.Reject("hero is dead");
        var c = Find(oc.ChestId);
        if (c is null || c.Kind != EntityKind.Chest) return CommandResult.Reject("not a chest");
        if (c.Opened) return CommandResult.Reject("already open");
        if (!InReach(Hero.Pos, c.Pos, GameConfig.ChestRange) && !CanReach(c.Pos)) return CommandResult.Reject("no path");
        ClearOrder(Hero);
        Hero.Order = CommandOrder.OpenChest;
        Hero.OrderTargetId = oc.ChestId;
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
        foreach (var e in _entities) if (e.Cooldown > 0) e.Cooldown--;
        TickHero();
        TickEnemies();
        TickFireballs();
    }

    void TickHero()
    {
        var h = Hero;
        if (!h.IsAlive) { ClearOrder(h); return; }
        switch (h.Order)
        {
            case CommandOrder.Move:
                Follow(h, GameConfig.HeroSpeed);
                if (!h.IsMoving) ClearOrder(h);
                break;

            case CommandOrder.OpenChest:
            {
                var c = Find(h.OrderTargetId);
                if (c is null || c.Opened) { ClearOrder(h); break; }
                if (InReach(h.Pos, c.Pos, GameConfig.ChestRange))
                {
                    c.Opened = true;
                    Emit(EventKind.ChestOpened, c.Id, h.Id, c.Pos, 0);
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
        Vec3 aim;
        if (h.OrderTargetId >= 0)
        {
            var t = Find(h.OrderTargetId);
            if (t is null || !t.IsAlive) { ClearOrder(h); return; }
            aim = t.Pos;
        }
        else
        {
            if (h.Weapon != WeaponKind.Fireball) { ClearOrder(h); return; }
            aim = h.OrderPoint!.Value;
        }

        if (!InAttackRange(aim)) { Chase(h, aim); return; }

        h.Path.Clear(); h.PathIndex = 0; h.PathGoalX = int.MinValue; // stand and act
        Face(h, aim);
        if (h.Cooldown > 0) return;

        if (h.Weapon == WeaponKind.Melee)
        {
            var t = Find(h.OrderTargetId)!;
            Emit(EventKind.MeleeSwing, h.Id, t.Id, t.Pos, 0);
            Damage(t, GameConfig.MeleeDamageMin + _rng.NextInt(0, GameConfig.MeleeDamageSpread), h.Id);
            h.Cooldown = GameConfig.MeleeCooldown;
        }
        else
        {
            var target = h.OrderTargetId >= 0
                ? new Vec3(aim.X, aim.Y + GameConfig.BansheeAimHeight, aim.Z)
                : new Vec3(aim.X, 0f, aim.Z);
            Launch(h, target);
            h.Cooldown = GameConfig.FireballCooldown;
            if (h.OrderTargetId < 0) ClearOrder(h); // a shot at the floor is one shot
        }
    }

    void Launch(Entity h, Vec3 target)
    {
        var from = new Vec3(h.Pos.X, GameConfig.FireballLaunchHeight, h.Pos.Z);
        float apex = GameConfig.FireballApex(from.GroundDistanceTo(target));
        var result = FireballTrace.Trace(Map, from, target, apex);
        int duration = Math.Max(1, (int)MathF.Ceiling(result.GroundLength * result.S / GameConfig.FireballSpeed * GameConfig.TickRate));
        _fireballs.Add(new Fireball { Start = from, Target = target, Apex = apex, Result = result, Duration = duration });
        Emit(EventKind.FireballLaunched, h.Id, -1, from, 0);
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
                Emit(EventKind.FireballHitWall, 0, -1, f.Result.Impact, 0);
                continue;
            }
            Emit(EventKind.FireballLanded, 0, -1, f.Result.Impact, 0);
            foreach (var e in _entities.ToArray())
                if (e.Kind == EntityKind.Banshee && e.IsAlive && e.Pos.GroundDistanceTo(f.Result.Impact) <= GameConfig.FireballSplash)
                    Damage(e, GameConfig.FireballDamageMin + _rng.NextInt(0, GameConfig.FireballDamageSpread), 0);
        }
    }

    /// <summary>Living enemies act in rank order (front first), each keeping its distance from those ahead; then leftover overlap is pushed out.</summary>
    void TickEnemies()
    {
        var ranked = RankedEnemies();
        var ahead = new List<Neighbour>(ranked.Count);
        foreach (var b in ranked)
        {
            TickBanshee(b, ahead);
            ahead.Add(NeighbourOf(b));
        }
        PushApart(ranked);
    }

    List<Entity> RankedEnemies()
    {
        var ranked = new List<(EnemyRank Rank, Entity Enemy)>();
        foreach (var e in _entities)
            if (e.Kind == EntityKind.Banshee && e.IsAlive) ranked.Add((new EnemyRank(e.State, PathLeft(e), e.Id), e));
        ranked.Sort((a, b) => a.Rank.CompareTo(b.Rank));
        return ranked.ConvertAll(r => r.Enemy);
    }

    /// <summary>How far an approaching enemy still has to walk; one with no path yet is last. Attacking and idle ones are not walking.</summary>
    static float PathLeft(Entity e)
    {
        if (e.State != EnemyState.Approach) return 0f;
        if (!e.IsMoving) return float.MaxValue;
        var at = e.Pos;
        float length = 0f;
        for (int i = e.PathIndex; i < e.Path.Count; i++)
        {
            length += at.GroundDistanceTo(e.Path[i]);
            at = e.Path[i];
        }
        return length;
    }

    void PushApart(List<Entity> ranked)
    {
        const float step = GameConfig.BansheeSpeed * GameConfig.TickSeconds;
        var placed = new List<Neighbour>(ranked.Count);
        foreach (var b in ranked)
        {
            MoveEnemy(b, _spacing.Push(b.Id, b.Pos, TypeTables.Entity(b.Kind).Spacing, step, placed));
            placed.Add(NeighbourOf(b));
        }
    }

    static Neighbour NeighbourOf(Entity e) => new(e.Pos, TypeTables.Entity(e.Kind).Spacing);

    /// <summary>Moves an enemy off its path (a slide or push); a new tile makes it plan again next tick, so no step crosses a wall.</summary>
    static void MoveEnemy(Entity e, Vec3 to)
    {
        bool newTile = to.TileX != e.Pos.TileX || to.TileZ != e.Pos.TileZ;
        e.Pos = to;
        if (newTile) e.RepathIn = 0;
    }

    /// <summary>One approach step along the path, kept clear of the enemies ahead.</summary>
    void Approach(Entity b, Vec3 target, IReadOnlyList<Neighbour> ahead)
    {
        if (!Plan(b, target)) return;
        var from = b.Pos;
        int pathIndex = b.PathIndex;
        var waypoint = b.IsMoving ? b.Path[b.PathIndex] : target;
        var aim = BodyLineClear(from, target) ? target : waypoint;
        Follow(b, GameConfig.BansheeSpeed);
        var to = b.Pos;
        var kept = _spacing.Step(b.Id, from, to, aim, TypeTables.Entity(b.Kind).Spacing, GameConfig.BansheeSpeed * GameConfig.TickSeconds, ahead);
        if (kept == to) return;
        b.Pos = from;
        b.PathIndex = pathIndex;
        MoveEnemy(b, kept);
    }

    /// <summary>The straight line is free of walls on both sides of the body, not only at its centre.</summary>
    bool BodyLineClear(Vec3 a, Vec3 b)
    {
        float dx = b.X - a.X, dz = b.Z - a.Z;
        float length = MathF.Sqrt(dx * dx + dz * dz);
        if (length <= 0f) return true;
        float sideX = -dz / length * GameConfig.EnemyWallClearance, sideZ = dx / length * GameConfig.EnemyWallClearance;
        return Map.LineClear(a.X + sideX, a.Z + sideZ, b.X + sideX, b.Z + sideZ) && Map.LineClear(a.X - sideX, a.Z - sideZ, b.X - sideX, b.Z - sideZ);
    }

    void TickBanshee(Entity b, IReadOnlyList<Neighbour> ahead)
    {
        var hero = Hero;
        float d = b.Pos.GroundDistanceTo(hero.Pos);
        if (!hero.IsAlive) { b.State = EnemyState.Idle; return; }

        switch (b.State)
        {
            case EnemyState.Idle:
                if (d <= GameConfig.BansheeAggroRange) b.State = EnemyState.Approach;
                break;
            case EnemyState.Approach:
                if (InReach(b.Pos, hero.Pos, GameConfig.BansheeAttackRange)) { b.State = EnemyState.Attack; break; }
                Approach(b, hero.Pos, ahead);
                break;
            case EnemyState.Attack:
                if (!InReach(b.Pos, hero.Pos, GameConfig.BansheeAttackRange * 1.25f)) { b.State = EnemyState.Approach; break; }
                Face(b, hero.Pos);
                if (b.Cooldown == 0)
                {
                    int dmg = GameConfig.BansheeDamageMin + _rng.NextInt(0, GameConfig.BansheeDamageSpread);
                    Emit(EventKind.BansheeAttack, b.Id, hero.Id, hero.Pos, dmg);
                    Damage(hero, dmg, b.Id);
                    b.Cooldown = GameConfig.BansheeAttackCooldown;
                }
                break;
        }
    }

    // ---- damage ----

    void Damage(Entity e, int amount, int sourceId)
    {
        if (!e.IsAlive) return;
        if (Immortal) { e.LastHitTick = TickCount; Emit(EventKind.EntityDamaged, e.Id, sourceId, e.Pos, amount); return; }
        e.Hp = Math.Max(0, e.Hp - amount);
        e.LastHitTick = TickCount;
        Emit(EventKind.EntityDamaged, e.Id, sourceId, e.Pos, amount);
        if (e.Hp > 0) return;
        if (e.Kind == EntityKind.Banshee) e.State = EnemyState.Dead;
        e.Path.Clear(); e.PathIndex = 0;
        Emit(EventKind.EntityDied, e.Id, sourceId, e.Pos, 0);
    }

    // ---- movement ----

    bool InAttackRange(Vec3 p) => Hero.Weapon == WeaponKind.Melee
        ? InReach(Hero.Pos, p, GameConfig.MeleeRange)
        : Hero.Pos.GroundDistanceTo(p) <= GameConfig.FireballRange;

    /// <summary>Close enough for a touch-range action, and no wall in between.</summary>
    bool InReach(Vec3 a, Vec3 b, float range) =>
        a.GroundDistanceTo(b) <= range && Map.LineClear(a.X, a.Z, b.X, b.Z);

    bool CanReach(Vec3 p) =>
        Map.IsFloor(p.TileX, p.TileZ) && Pathfinder.FindPath(Map, (Hero.Pos.TileX, Hero.Pos.TileZ), (p.TileX, p.TileZ)).Found;

    /// <summary>Walk towards a moving or fixed target.</summary>
    void Chase(Entity e, Vec3 target)
    {
        if (Plan(e, target)) Follow(e, GameConfig.HeroSpeed);
    }

    /// <summary>Re-plans the path when due (the target's tile changed, or the interval passed). False if there is no path.</summary>
    bool Plan(Entity e, Vec3 target)
    {
        int gx = target.TileX, gz = target.TileZ;
        bool stale = e.PathGoalX != gx || e.PathGoalZ != gz;
        if (e.RepathIn > 0) e.RepathIn--;
        if (stale || (!e.IsMoving && e.RepathIn == 0) || e.RepathIn == 0 && e.Kind == EntityKind.Banshee)
        {
            var p = Pathfinder.FindPath(Map, (e.Pos.TileX, e.Pos.TileZ), (gx, gz));
            e.RepathIn = GameConfig.RepathInterval;
            if (!p.Found) { e.Path.Clear(); e.PathIndex = 0; e.PathGoalX = gx; e.PathGoalZ = gz; if (e.Kind == EntityKind.Hero) ClearOrder(e); return false; }
            SetPath(e, p.Waypoints.ToList(), gx, gz);
        }
        return true;
    }

    static void SetPath(Entity e, List<Vec3> waypoints, int goalX, int goalZ)
    {
        e.Path = waypoints; e.PathIndex = 0; e.PathGoalX = goalX; e.PathGoalZ = goalZ;
    }

    static void ClearOrder(Entity e)
    {
        e.Order = CommandOrder.None; e.OrderTargetId = -1; e.OrderPoint = null;
        e.Path = new List<Vec3>(); e.PathIndex = 0; e.PathGoalX = int.MinValue; e.PathGoalZ = int.MinValue;
    }

    void Follow(Entity e, float speed)
    {
        float step = speed * GameConfig.TickSeconds;
        while (e.PathIndex < e.Path.Count && step > 0f)
        {
            var wp = e.Path[e.PathIndex];
            var target = new Vec3(wp.X, e.Pos.Y, wp.Z);
            float d = e.Pos.GroundDistanceTo(target);
            Face(e, target);
            if (d <= step)
            {
                e.Pos = target; step -= d; e.PathIndex++;
            }
            else
            {
                float k = step / d;
                e.Pos = new Vec3(e.Pos.X + (target.X - e.Pos.X) * k, e.Pos.Y, e.Pos.Z + (target.Z - e.Pos.Z) * k);
                step = 0f;
            }
        }
    }

    static void Face(Entity e, Vec3 at)
    {
        float dx = at.X - e.Pos.X, dz = at.Z - e.Pos.Z;
        if (dx * dx + dz * dz > 1e-8f) e.Facing = MathF.Atan2(dx, dz);
    }

    Entity? Find(int id) => id >= 0 && id < _entities.Count ? _entities[id] : null;

    void Emit(EventKind kind, int entityId, int otherId, Vec3 pos, int amount) =>
        _events.Add(new WorldEvent(TickCount, kind, entityId, otherId, pos, amount));

    // ---- determinism check ----

    /// <summary>A hash of the whole state, for the determinism test and for spotting desyncs.</summary>
    public ulong StateHash()
    {
        ulong h = 14695981039346656037UL;
        void Mix(ulong v) { h ^= v; h *= 1099511628211UL; }
        void MixF(float f) => Mix((ulong)BitConverter.SingleToInt32Bits(f) & 0xFFFFFFFFUL);

        Mix((ulong)TickCount); Mix(_rng.State);
        foreach (var e in _entities)
        {
            Mix((ulong)e.Id); Mix((ulong)e.Kind); Mix((ulong)e.Hp); Mix((ulong)e.Cooldown);
            MixF(e.Pos.X); MixF(e.Pos.Y); MixF(e.Pos.Z); MixF(e.Facing);
            Mix((ulong)e.State); Mix((ulong)e.Order); Mix((ulong)(e.OrderTargetId + 1)); Mix((ulong)e.Weapon);
            Mix(e.TorchLit ? 1UL : 0UL);
            foreach (var item in e.Equipment) Mix((ulong)item);
            Mix(e.Opened ? 1UL : 0UL); Mix((ulong)e.PathIndex); Mix((ulong)e.Path.Count);
        }
        foreach (var f in _fireballs) { Mix((ulong)f.Age); MixF(f.Result.Impact.X); MixF(f.Result.Impact.Z); }
        return h;
    }
}
