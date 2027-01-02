using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Enemies;
using Game.Core.Entities;
using Game.Core.Heroes;
using Game.Core.Items;
using Game.Core.Maps;
using Game.Core.Movement;
using Game.Core.State;

namespace Game.Core;

/// <summary>
/// The whole simulation. Fixed timestep (one <see cref="Tick"/> is 1/30 s), seeded randomness, no clock.
/// The client sends commands with <see cref="Submit"/>, calls <see cref="Tick"/> at the fixed rate,
/// reads the state, and drains <see cref="DrainEvents"/>.
/// </summary>
public sealed class World
{
    readonly WorldState _state;
    readonly EventLog _events;
    readonly Footing _footing;
    readonly HeroOrders _heroOrders;
    readonly HeroTurn _heroTurn;
    readonly EnemyTurns _enemyTurns;
    readonly Fireballs _fireballs;
    readonly ChestRewards _rewards;

    public World(WorldSetup setup)
    {
        _state = new WorldState(setup);
        _events = new EventLog(() => _state.TickCount);
        var footing = _footing = new Footing(setup.Map, setup.Balance);
        var awareness = new Awareness(_state, _events);
        _rewards = new ChestRewards(_state, _events, footing);
        var damage = new Damage(_state, _events, creature => _enemyTurns!.ReactToBeingHurt(creature), _rewards);
        _fireballs = new Fireballs(_state, _events, damage);
        var walking = new Walking(_state, footing);
        var crowd = new Crowd(_state, footing, walking);
        _enemyTurns = new EnemyTurns(_state, crowd, new BehaviourTable(_state, _events, footing, awareness, crowd, damage, _fireballs));
        var reach = new HeroReach(_state, footing);
        var cast = new HeroCast(_state, _events, _fireballs);
        _heroOrders = new HeroOrders(_state, footing, reach, cast);
        _heroTurn = new HeroTurn(_state, _events, reach, cast, walking, damage, awareness, _rewards);
    }

    public TileMap Map => _state.Map;
    /// <summary>The seed its randomness comes from; with the same setup it plays the same.</summary>
    public ulong Seed => _state.Seed;
    /// <summary>How many enemies it started with, disguised ones included.</summary>
    public int EnemyCount => _state.Entities.Count(e => TypeTables.IsEnemy(e.Kind));
    /// <summary>The numbers this world is played with.</summary>
    public Balance Balance => _state.Balance;
    public int TickCount => _state.TickCount;
    public Entity Hero => _state.Hero;
    /// <summary>Whether it is still being played, or how it ended. Once ended it takes no more orders; the clock goes on.</summary>
    public WorldOutcome Outcome => _state.Outcome;
    /// <summary>The hero's orders, weapon and cooldown.</summary>
    public HeroControl HeroControl => _state.HeroControl;
    public IReadOnlyList<Entity> Entities => _state.Entities;
    public IReadOnlyList<Fireball> Fireballs => _fireballs.Items;
    /// <summary>What lies on the floor for the hero to walk over.</summary>
    public IReadOnlyList<Pickup> Pickups => _rewards.Items;
    /// <summary>Test aid for the stress run (not a rule): damage is reported as usual but nobody loses hit points, so a long run keeps the same enemies alive.</summary>
    public bool Immortal { get => _state.Immortal; set => _state.Immortal = value; }

    /// <summary>His state as things are now, to save and restore. Throws when he is dead: there is none to restore then.</summary>
    public HeroState HeroState()
    {
        var loadout = Hero.Loadout;
        var items = Enum.GetValues<EquipSlot>().ToDictionary(slot => slot, slot => loadout[slot]);
        return new HeroState(Hero.Hp, HeroControl.HasFireStaff, HeroControl.Weapon, loadout.TorchLit, items);
    }

    /// <summary>Whether the hero can stand at this point: not in a wall, and not on terrain that bars him, such as lava.</summary>
    public bool HeroCanEnter(Vec3 point) => _footing.HeroGround.IsFloor(point.TileX, point.TileZ);

    /// <summary>Puts an item (a <see cref="TypeTables"/> id, or <see cref="TypeTables.NoItem"/>) in an equipment slot. False if the entity or item is unknown or the item does not fit the slot.</summary>
    public bool Equip(int entityId, EquipSlot slot, int itemId)
    {
        var e = _state.Find(entityId);
        if (e == null) return false;
        if (itemId != TypeTables.NoItem && TypeTables.Item(itemId)?.Slot != slot) return false;
        e.Loadout.Put(slot, itemId);
        return true;
    }

    public List<WorldEvent> DrainEvents() => _events.Drain();

    public CommandResult Submit(Command command) => command switch
    {
        SelectWeapon sw => _heroOrders.SelectWeapon(sw),
        ToggleTorch => _heroOrders.ToggleTorch(),
        MoveTo mt => _heroOrders.Move(mt),
        Attack at => _heroOrders.Attack(at),
        OpenChest oc => _heroOrders.OpenChest(oc),
        InstantCast ic => _heroOrders.InstantCast(ic),
        _ => CommandResult.Reject("unknown command"),
    };

    /// <summary>For the client's aiming: the point the hero's ball goes to for an aim here, which his range may cut short.</summary>
    public Vec3 FireballTarget(Vec3 aim) => _fireballs.HeroTarget(aim);

    /// <summary>For the client's aiming: where a fireball fired now with this aim would land or hit.</summary>
    public FireballResult PreviewFireball(Vec3 aim) => _fireballs.Preview(aim);

    /// <summary>One step of time. Once the game has ended only the clock moves on: whatever ends it is the last thing to happen.</summary>
    public void Tick()
    {
        _state.NextTick();
        foreach (var act in TickActions())
        {
            if (!_state.HeroInPlay) return; // asked here alone, so that nothing which takes part in a tick has to
            act();
        }
    }

    /// <summary>A hash of the whole state, for the determinism test and for spotting desyncs.</summary>
    public ulong StateHash() => StateHasher.Hash(_state, _fireballs.Items, _rewards.Items);

    /// <summary>What a tick does, one actor at a time, in order.</summary>
    IEnumerable<Action> TickActions()
    {
        yield return AdvanceCooldowns;
        yield return _heroTurn.Tick;
        foreach (var act in _enemyTurns.TickActions()) yield return act;
        foreach (var act in _fireballs.TickActions()) yield return act;
        yield return _rewards.TakePickups; // after every blow, so one that hurts him while he stands on an item counts
    }

    void AdvanceCooldowns()
    {
        foreach (var e in _state.Entities)
        {
            e.Control?.CoolDown();
            e.Brain?.CoolDown();
        }
    }
}
