using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Entities;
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
        AddHero(setup.HeroStart);
        foreach (var chest in setup.Chests) AddChest(chest);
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

    public void NextTick() => TickCount++;

    public Entity? Find(int id) => id >= 0 && id < _entities.Count ? _entities[id] : null;

    public static Brain BrainOf(Entity e) => e.Brain ?? throw new InvalidOperationException($"entity {e.Id} ({e.Kind}) has no brain");

    public static PathWalker WalkerOf(Entity e) => e.Walker ?? throw new InvalidOperationException($"entity {e.Id} ({e.Kind}) does not walk");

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
