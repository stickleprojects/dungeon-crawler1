using System;
using Game.Core.Combat;
using Game.Core.Enemies;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Core.Movement;
using Game.Core.State;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Enemies;

public class EnemyTurnsTests
{
    // Breaks if last tick's neighbours are kept, so that monsters keep clear of where others no longer are.
    [Fact]
    public void Each_tick_keeps_only_its_own_neighbours_ahead()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(12, 5));
        var state = new WorldState(new WorldSetup(map, 1, new Vec3(1.5f, 0f, 2.5f),
            [new(EntityKind.Banshee, new Vec3(7.5f, 0f, 1.5f)), new(EntityKind.Banshee, new Vec3(7.5f, 0f, 3.5f))],
            Array.Empty<Vec3>(), TestBalance.Shipped));
        var events = new EventLog(() => state.TickCount);
        var footing = new Footing(map, TestBalance.Shipped);
        var crowd = new Crowd(state, footing, new Walking(state, footing));
        var damage = new Damage(state, events, _ => { }, new ChestRewards(state, events, footing));
        var turns = new EnemyTurns(state, crowd,
            new BehaviourTable(state, events, footing, new Awareness(state, events), crowd, damage, new Fireballs(state, events, damage)));

        for (int tick = 0; tick < 2; tick++)
            foreach (var act in turns.TickActions()) act();

        Assert.Equal(state.Entities.Count - 1, crowd.Ahead.Count); // all but the hero, once each
    }
}
