using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Heroes;
using Game.Core.Items;
using Game.Core.Maps;
using Game.Core.Movement;

namespace Game.Core.State;

/// <summary>
/// What a world holds that its parts share: the map, the numbers, the random stream, the clock and the entities. An entity's id is its
/// place in the list.
/// </summary>
internal sealed class WorldState
{
    readonly List<Entity> _entities = new();

    public WorldState(WorldSetup setup)
    {
        Map = setup.Map;
        Balance = setup.Balance;
        Seed = setup.Seed;
        Rng = new Rng(setup.Seed);
        AddHero(setup.HeroStart, setup.SwordOnly, setup.Carried);
        int chests = 0;
        foreach (var chest in setup.Chests)
        {
            AddChest(chest, chests == setup.GoalChest, setup.ChestGifts.GetValueOrDefault(chests));
            chests++;
        }
        if (setup.GoalChest is int goal && (goal < 0 || goal >= chests))
            throw new ArgumentOutOfRangeException(nameof(setup), goal, $"{nameof(WorldSetup.GoalChest)} names no chest; there are {chests}");
        foreach (int place in setup.ChestGifts.Keys)
            if (place < 0 || place >= chests)
                throw new ArgumentOutOfRangeException(nameof(setup), place, $"{nameof(WorldSetup.ChestGifts)} names no chest; there are {chests}");
        foreach (var enemy in setup.Enemies) AddEnemy(enemy.Kind, enemy.Pos);
    }

    public TileMap Map { get; }
    public Balance Balance { get; }
    public ulong Seed { get; }
    /// <summary>The one random stream: the order of the draws is part of what a seed means.</summary>
    public Rng Rng { get; }
    public int TickCount { get; private set; }
    /// <summary>Test aid for the stress run (not a rule): see <see cref="World.Immortal"/>.</summary>
    public bool Immortal { get; set; }
    public IReadOnlyList<Entity> Entities => _entities;
    public Entity Hero => _entities[0];
    public HeroControl HeroControl => Hero.Control ?? throw new InvalidOperationException($"entity {Hero.Id} ({Hero.Kind}) has no hero control");

    /// <summary>The goal chest has been opened.</summary>
    public bool LevelCleared { get; private set; }
    public WorldOutcome Outcome => LevelCleared ? WorldOutcome.LevelCleared : Hero.IsAlive ? WorldOutcome.Playing : WorldOutcome.HeroDead;
    /// <summary>He takes orders and enemies go for him: the game is neither won nor lost.</summary>
    public bool HeroInPlay => Outcome == WorldOutcome.Playing;

    public void ClearLevel() => LevelCleared = true;

    public void NextTick() => TickCount++;

    public Entity? Find(int id) => id >= 0 && id < _entities.Count ? _entities[id] : null;

    public static Brain BrainOf(Entity e) => e.Brain ?? throw new InvalidOperationException($"entity {e.Id} ({e.Kind}) has no brain");

    public static PathWalker WalkerOf(Entity e) => e.Walker ?? throw new InvalidOperationException($"entity {e.Id} ({e.Kind}) does not walk");

    void AddHero(Vec3 start, bool swordOnly, LevelCarryOver? carried)
    {
        var hero = new Entity(_entities.Count, EntityKind.Hero, start, Balance.MaxHpOf(EntityKind.Hero))
        {
            Control = new HeroControl(hasFireStaff: carried?.HasFireStaff ?? !swordOnly),
            Walker = new PathWalker(),
        };
        hero.Loadout.Put(EquipSlot.Light, TypeTables.TorchItem); // carried from the start, put away
        _entities.Add(hero);
        if (carried != null) CarryHeroOver(carried);
    }

    /// <summary>Gives the newly made hero what he brings from the level before.</summary>
    void CarryHeroOver(LevelCarryOver carried)
    {
        if (carried.Hp > Hero.MaxHp)
            throw new InvalidLevelCarryOverException(LevelCarryOverTextCodec.HpKey, $"{carried.Hp} is more than his {Hero.MaxHp}");
        Hero.LoseHp(Hero.MaxHp - carried.Hp);
        foreach (var slot in Enum.GetValues<EquipSlot>()) Hero.Loadout.Put(slot, carried.Items[(int)slot]);
        if (carried.TorchLit) Hero.Loadout.ToggleTorch();
        HeroControl.Select(carried.Weapon);
    }

    void AddChest(Vec3 pos, bool isGoal, ChestContents contents) =>
        _entities.Add(new Entity(_entities.Count, EntityKind.Chest, pos, Balance.MaxHpOf(EntityKind.Chest)) { Openable = new Openable(isGoal, contents) });

    void AddEnemy(EntityKind kind, Vec3 pos)
    {
        var feet = new Vec3(pos.X, Balance.EnemyOf(kind).FloatHeight, pos.Z);
        _entities.Add(new Entity(_entities.Count, kind, feet, Balance.MaxHpOf(kind))
        {
            Brain = new Brain(),
            Walker = new PathWalker(),
        });
    }
}
