using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Entities;
using Game.Core.State;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Heroes;

/// <summary>Winning by opening the goal chest, and what stops when he has.</summary>
public class WinningTests
{
    static readonly Vec3 _hero = new(5.5f, 0f, 4.5f);
    static readonly Vec3 _chest = new(6.5f, 0f, 4.5f);
    static readonly Vec3 _beside = new(4.5f, 0f, 4.5f);
    static readonly Vec3 _far = new(19.5f, 0f, 4.5f);
    const int ManyTicks = GameConfig.TickRate * 10;

    static WorldSetup Setup(int? goal, EntityKind? enemy = null, Vec3? at = null) => new(
        TestWorlds.Map(TestWorlds.OpenRoom(22, 8)), 1, _hero,
        enemy.HasValue ? [new EnemyPlacement(enemy.Value, at!.Value)] : [], [_chest], TestBalance.Shipped)
    { GoalChest = goal };

    static World WithGoal(EntityKind? enemy = null, Vec3? at = null) => new(Setup(0, enemy, at));

    static Entity Chest(World w) => w.Entities.Single(e => e.Kind == EntityKind.Chest);

    static List<WorldEvent> Open(World w)
    {
        Assert.True(w.Submit(new OpenChest(Chest(w).Id)).Accepted);
        var events = new List<WorldEvent>();
        for (int i = 0; i < ManyTicks && !Chest(w).IsOpened; i++) events.AddRange(TestWorlds.Run(w, 1));
        Assert.True(Chest(w).IsOpened);
        return events;
    }

    // Breaks if winning waits for the monsters to die, or is not told to the client.
    [Fact]
    public void Opening_the_goal_chest_wins_with_a_monster_still_alive()
    {
        var w = WithGoal(EntityKind.Banshee, _far);

        var events = Open(w);

        Assert.Equal(WorldOutcome.LevelCleared, w.Outcome);
        Assert.Equal(Chest(w).Id, Assert.Single(events, e => e.Kind == EventKind.LevelCleared).EntityId);
        Assert.Contains(w.Entities, e => e.IsEnemy && e.IsAlive);
    }

    // Breaks if any chest wins.
    [Fact]
    public void Opening_another_chest_does_not_win()
    {
        var w = new World(Setup(goal: null));

        Open(w);

        Assert.Equal(WorldOutcome.Playing, w.Outcome);
    }

    [Fact]
    public void A_won_game_refuses_orders()
    {
        var w = WithGoal(EntityKind.Banshee, _far);
        Open(w);
        var banshee = w.Entities.Single(e => e.IsEnemy).Id;

        Command[] orders = [new MoveTo(_beside), new Attack(banshee), new OpenChest(Chest(w).Id), new ToggleTorch()];

        Assert.All(orders, order => Assert.Equal("level cleared", w.Submit(order).Reason));
    }

    // Breaks if monsters go on attacking a hero who has won, and could kill him on the win screen.
    [Fact]
    public void A_monster_that_was_attacking_stops_once_he_has_won()
    {
        var w = WithGoal(EntityKind.Banshee, _beside);
        for (int i = 0; i < ManyTicks && w.Hero.Hp == w.Hero.MaxHp; i++) w.Tick();
        Assert.True(w.Hero.Hp < w.Hero.MaxHp);
        Open(w);
        int hp = w.Hero.Hp;

        TestWorlds.Run(w, ManyTicks);

        Assert.Equal(hp, w.Hero.Hp);
        Assert.Equal(BrainState.Idle, w.Entities.Single(e => e.IsEnemy).Brain!.State);
    }

    // Breaks if something already on its way (a lit fuse) can still hurt him after he has won.
    [Fact]
    public void A_burst_already_lit_does_not_hurt_him_after_the_win()
    {
        var w = WithGoal(EntityKind.EmberWisp, _beside);
        var wisp = w.Entities.Single(e => e.Kind == EntityKind.EmberWisp);
        for (int i = 0; i < ManyTicks && wisp.Brain!.State != BrainState.WindUp; i++) w.Tick();
        Open(w);
        Assert.True(wisp.IsAlive, "the fuse must still be burning for this test to mean anything");

        TestWorlds.Run(w, ManyTicks);

        Assert.False(wisp.IsAlive);
        Assert.Equal(w.Hero.MaxHp, w.Hero.Hp);
    }

    [Fact]
    public void A_dead_hero_cannot_win()
    {
        var w = WithGoal();
        Assert.True(w.Submit(new OpenChest(Chest(w).Id)).Accepted);
        w.Hero.LoseHp(w.Hero.MaxHp);

        TestWorlds.Run(w, ManyTicks);

        Assert.False(Chest(w).IsOpened);
        Assert.Equal(WorldOutcome.HeroDead, w.Outcome);
    }

    // Breaks if two games that differ only in having been won hash the same.
    [Fact]
    public void The_state_hash_tells_a_won_game_from_one_in_play()
    {
        var playing = new WorldState(Setup(0));
        var won = new WorldState(Setup(0));

        won.ClearLevel();

        Assert.NotEqual(StateHasher.Hash(playing, [], []), StateHasher.Hash(won, [], []));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void A_goal_that_names_no_chest_is_rejected(int goal) =>
        Assert.Equal(goal, Assert.Throws<ArgumentOutOfRangeException>(() => new World(Setup(goal))).ActualValue);
}
