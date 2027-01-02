using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;
using static Game.Core.Entities.BrainState;

namespace Game.Core.Tests.Enemies;

/// <summary>
/// The state machine of docs/adr/184-creature-states.md, checked over seeded fights: the classes themselves do not refuse a change of
/// state that should not happen.
/// </summary>
public class BrainTransitionTests
{
    const int Seeds = 20, HallWidth = 30, HallDepth = 9;

    static readonly Dictionary<EnemyBehaviour, (BrainState From, BrainState To)[]> _permittedChanges = new()
    {
        [EnemyBehaviour.Melee] = [(Idle, Approach), (Approach, BrainState.Attack), (BrainState.Attack, Approach)],
        [EnemyBehaviour.WindUp] = [(Idle, Approach), (Approach, WindUp), (WindUp, Recover), (Recover, Approach)],
        [EnemyBehaviour.KeepDistance] = [(Idle, Approach), (Approach, WindUp), (WindUp, Approach)],
        [EnemyBehaviour.Ambush] = [(Idle, Waking), (Waking, Approach), (Approach, WindUp), (WindUp, Approach)],
        [EnemyBehaviour.Burst] = [(Idle, Approach), (Approach, WindUp)],
        [EnemyBehaviour.HomeGround] = [(Idle, Approach), (Approach, WindUp), (WindUp, Recover), (Recover, Approach)],
    };

    /// <summary>
    /// The table's rows, death from any state, and the two ticks that make two changes: a blow rouses an idle one before its own turn,
    /// and a fleeing one goes from recovering through approach to a wind-up.
    /// </summary>
    static bool IsPermitted(EnemyBehaviour behaviour, BrainState from, BrainState to)
    {
        var rows = _permittedChanges[behaviour];
        if (to == Dead || rows.Contains((from, to))) return true;
        if (behaviour == EnemyBehaviour.HomeGround && from == Recover && to == WindUp) return true;
        return from == Idle && rows.Any(rouse => rouse.From == Idle && rows.Contains((rouse.To, to)));
    }

    static World FightWorld(EntityKind kind, ulong seed)
    {
        var rows = TestWorlds.OpenRoom(HallWidth, HallDepth);
        for (int z = 0; z < HallDepth; z++) rows[z] = rows[z][..^4] + "~~~~";
        return new World(new WorldSetup(TestWorlds.Map(rows), seed, new Vec3(2.5f, 0f, 4.5f),
            [new(kind, new Vec3(8.5f, 0f, 3.5f)), new(kind, new Vec3(12.5f, 0f, 5.5f))], Array.Empty<Vec3>(), TestBalance.Shipped));
    }

    // Breaks if a creature changes state in a way its table has no row for.
    [Theory]
    [InlineData(EntityKind.Banshee)]
    [InlineData(EntityKind.HollowWarden)]
    [InlineData(EntityKind.CinderShade)]
    [InlineData(EntityKind.GnashingCoffer)]
    [InlineData(EntityKind.EmberWisp)]
    [InlineData(EntityKind.SlagCrawler)]
    public void A_creature_changes_state_only_as_its_table_says(EntityKind kind)
    {
        var behaviour = TypeTables.ShapeOf(kind).Behaviour;
        var unexpected = new List<string>();
        int changes = 0;
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            var world = FightWorld(kind, seed);
            var monsters = world.Entities.Where(e => e.Brain != null).ToList();
            var before = monsters.Select(e => e.Brain!.State).ToList();
            for (int tick = 0; tick < GameConfig.TickRate * 30; tick++)
            {
                // He fights whichever is left, and stands off now and then, so that blows are given and escaped.
                var next = monsters.FirstOrDefault(e => e.IsAlive);
                // One that still passes for a chest cannot be attacked, so he walks up to it.
                if (next != null && tick % (GameConfig.TickRate * 3) == 0) world.Submit(next.IsDisguised ? new MoveTo(next.Pos) : (Command)new Attack(next.Id));
                else if (next != null && tick % (GameConfig.TickRate * 3) == GameConfig.TickRate * 2) world.Submit(new MoveTo(new Vec3(2.5f, 0f, 4.5f)));
                world.Tick();
                world.DrainEvents();
                for (int i = 0; i < monsters.Count; i++)
                {
                    var now = monsters[i].Brain!.State;
                    if (now == before[i]) continue;
                    changes++;
                    if (!IsPermitted(behaviour, before[i], now)) unexpected.Add($"seed {seed} tick {tick}: {before[i]} to {now}");
                    before[i] = now;
                }
            }
        }
        Assert.Empty(unexpected);
        Assert.NotEqual(0, changes); // or the fights reached nothing, and the check proved nothing
    }
}
