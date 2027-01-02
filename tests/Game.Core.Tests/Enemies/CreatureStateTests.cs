using System;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Enemies;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Core.Movement;
using Game.Core.State;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Enemies;

/// <summary>
/// Each state by itself, acting on a target the test chooses: a second monster, on the far side of the monster from the hero, so that a
/// state which goes for the hero instead does not pass.
/// </summary>
public class CreatureStateTests
{
    const int HallWidth = 30, HallDepth = 7;
    const float Row = 3.5f, HeroX = 2.5f, MonsterX = 14.5f;
    /// <summary>Units from the monster to its target when it must be in reach of every kind of blow.</summary>
    const float InReachDistance = 0.6f;
    /// <summary>Units from the monster to its target when it is out of every blow's reach but within notice.</summary>
    const float NoticeDistance = 4f;

    sealed class FixedTarget(Entity? chosen) : ITargetLookup
    {
        public bool TryGet(Entity creature, out Entity target)
        {
            target = chosen!;
            return chosen != null;
        }
    }

    sealed class Fixture
    {
        public Fixture(EntityKind kind, float targetAway = InReachDistance)
        {
            var map = TestWorlds.Map(TestWorlds.OpenRoom(HallWidth, HallDepth));
            State = new WorldState(new WorldSetup(map, 1, new Vec3(HeroX, 0f, Row), new EnemyPlacement[]
            {
                new(kind, new Vec3(MonsterX, 0f, Row)),
                new(EntityKind.Banshee, new Vec3(MonsterX + targetAway, 0f, Row)),
            }, Array.Empty<Vec3>(), TestBalance.Shipped));
            Events = new EventLog(() => State.TickCount);
            Footing = new Footing(map, TestBalance.Shipped);
            Crowd = new Crowd(State, Footing, new Walking(State, Footing));
            Damage = new Damage(State, Events, _ => { }, new ChestRewards(State, Events, Footing));
            Fireballs = new Fireballs(State, Events, Damage);
            Awareness = new Awareness(State, Events);
            Blows = new Blows(State, Events, Damage);
        }

        public WorldState State { get; }
        public EventLog Events { get; }
        public Footing Footing { get; }
        public Crowd Crowd { get; }
        public Damage Damage { get; }
        public Fireballs Fireballs { get; }
        public Awareness Awareness { get; }
        public Blows Blows { get; }
        public Entity Monster => State.Entities[1];
        public Entity Target => State.Entities[2];
        public ITargetLookup AimedAtTarget => new FixedTarget(Target);
        public static ITargetLookup NoTarget => new FixedTarget(null);
        public Brain Brain => Monster.Brain!;
        public EnemyType Type => Monster.StatBlock!;

        public void SetState(BrainState state) => Brain.Become(state);
    }

    // Breaks if idle stops asking for the target, and looks at the hero, who is beyond notice.
    [Fact]
    public void Idle_goes_for_a_target_it_notices()
    {
        var f = new Fixture(EntityKind.Banshee, NoticeDistance);
        new IdleState(f.AimedAtTarget, f.Awareness).Tick(f.Monster);
        Assert.Equal(BrainState.Approach, f.Brain.State);
    }

    // Breaks if idle notices someone when there is no target.
    [Fact]
    public void Idle_with_no_target_stays_idle()
    {
        var f = new Fixture(EntityKind.Banshee, NoticeDistance);
        new IdleState(Fixture.NoTarget, f.Awareness).Tick(f.Monster);
        Assert.Equal(BrainState.Idle, f.Brain.State);
    }

    // Breaks if being hurt no longer brings an idle creature that wakes when hurt.
    [Fact]
    public void Idle_comes_when_hurt()
    {
        var f = new Fixture(EntityKind.Banshee);
        new IdleState(f.AimedAtTarget, f.Awareness).ReactToBeingHurt(f.Monster);
        Assert.Equal(BrainState.Approach, f.Brain.State);
    }

    // Breaks if a disguised creature skips waking, or wakes to face the hero rather than its target.
    [Fact]
    public void Disguised_wakes_to_a_target_it_notices()
    {
        var f = new Fixture(EntityKind.GnashingCoffer, InReachDistance);
        new DisguisedState(f.AimedAtTarget, f.Awareness).Tick(f.Monster);
        var woke = Assert.Single(f.Events.Drain());
        Assert.Equal((BrainState.Waking, EventKind.EnemyWoke, f.Target.Id), (f.Brain.State, woke.Kind, woke.OtherId));
    }

    // Breaks if hurting a disguised creature only sends it approaching, as it does an idle one.
    [Fact]
    public void Disguised_wakes_when_hurt()
    {
        var f = new Fixture(EntityKind.GnashingCoffer, NoticeDistance);
        new DisguisedState(f.AimedAtTarget, f.Awareness).ReactToBeingHurt(f.Monster);
        Assert.Equal(BrainState.Waking, f.Brain.State);
    }

    // Breaks if a melee approach walks to the hero instead of its target.
    [Fact]
    public void A_melee_approach_walks_towards_its_target()
    {
        var f = new Fixture(EntityKind.Banshee, NoticeDistance);
        f.SetState(BrainState.Approach);
        new MeleeApproachState(f.AimedAtTarget, f.State, f.Crowd).Tick(f.Monster);
        Assert.True(f.Monster.Pos.X > MonsterX);
    }

    // Breaks if a melee creature in reach does not turn to striking.
    [Fact]
    public void A_melee_approach_in_reach_attacks()
    {
        var f = new Fixture(EntityKind.Banshee);
        f.SetState(BrainState.Approach);
        new MeleeApproachState(f.AimedAtTarget, f.State, f.Crowd).Tick(f.Monster);
        Assert.Equal(BrainState.Attack, f.Brain.State);
    }

    // Breaks if an approach carries on with no one to approach.
    [Fact]
    public void An_approach_with_no_target_goes_idle()
    {
        var f = new Fixture(EntityKind.Banshee);
        f.SetState(BrainState.Approach);
        new MeleeApproachState(Fixture.NoTarget, f.State, f.Crowd).Tick(f.Monster);
        Assert.Equal(BrainState.Idle, f.Brain.State);
    }

    // Breaks if the blow lands on the hero, or not at all.
    [Fact]
    public void A_melee_attack_strikes_its_target()
    {
        var f = new Fixture(EntityKind.Banshee);
        f.SetState(BrainState.Attack);
        new MeleeAttackState(f.AimedAtTarget, f.State, f.Events, f.Damage).Tick(f.Monster);
        Assert.True(f.Target.Hp < f.Target.MaxHp);
        Assert.Equal(f.State.Hero.MaxHp, f.State.Hero.Hp);
    }

    // Breaks if a state asks whether the game is on: nothing ticks then, which is the world's business alone.
    [Fact]
    public void A_melee_attack_strikes_even_in_a_won_game()
    {
        var f = new Fixture(EntityKind.Banshee);
        f.SetState(BrainState.Attack);
        f.State.ClearLevel();
        new MeleeAttackState(f.AimedAtTarget, f.State, f.Events, f.Damage).Tick(f.Monster);
        Assert.True(f.Target.Hp < f.Target.MaxHp);
    }

    // Breaks if a melee creature goes on striking at a target that has got away.
    [Fact]
    public void A_melee_attack_out_of_reach_follows()
    {
        var f = new Fixture(EntityKind.Banshee, NoticeDistance);
        f.SetState(BrainState.Attack);
        new MeleeAttackState(f.AimedAtTarget, f.State, f.Events, f.Damage).Tick(f.Monster);
        Assert.Equal(BrainState.Approach, f.Brain.State);
    }

    // Breaks if an attack carries on with no one to attack.
    [Fact]
    public void A_melee_attack_with_no_target_goes_idle()
    {
        var f = new Fixture(EntityKind.Banshee);
        f.SetState(BrainState.Attack);
        new MeleeAttackState(Fixture.NoTarget, f.State, f.Events, f.Damage).Tick(f.Monster);
        Assert.Equal(BrainState.Idle, f.Brain.State);
    }

    // Breaks if a creature that warns strikes at once, or does not wind up in reach.
    [Fact]
    public void A_wind_up_approach_in_reach_winds_up()
    {
        var f = new Fixture(EntityKind.HollowWarden);
        f.SetState(BrainState.Approach);
        new WindUpApproachState(f.AimedAtTarget, f.State, f.Crowd, f.Blows).Tick(f.Monster);
        Assert.Equal((BrainState.WindUp, f.Type.AttackCooldown), (f.Brain.State, f.Brain.Cooldown));
    }

    // Breaks if a wind-up starts before the cooldown of the last one is over.
    [Fact]
    public void A_wind_up_approach_waits_out_its_cooldown()
    {
        var f = new Fixture(EntityKind.HollowWarden);
        f.SetState(BrainState.Approach);
        f.Brain.StartCooldown(1);
        new WindUpApproachState(f.AimedAtTarget, f.State, f.Crowd, f.Blows).Tick(f.Monster);
        Assert.Equal(BrainState.Approach, f.Brain.State);
    }

    // Breaks if the blow comes before the warning has run its ticks.
    [Fact]
    public void A_warned_blow_holds_until_its_time_is_up()
    {
        var f = new Fixture(EntityKind.HollowWarden);
        f.Blows.StartWindUp(f.Monster, f.Target);
        new WindUpMeleeState(f.AimedAtTarget, f.Blows).Tick(f.Monster);
        Assert.Equal((BrainState.WindUp, f.Target.MaxHp), (f.Brain.State, f.Target.Hp));
    }

    // Breaks if the warned blow misses its target, or does not recover after it.
    [Fact]
    public void A_warned_blow_strikes_its_target_and_recovers()
    {
        var f = new Fixture(EntityKind.HollowWarden);
        f.Blows.StartWindUp(f.Monster, f.Target);
        f.Brain.StartCooldown(f.Type.AttackCooldown - f.Type.WindUpTicks);
        new WindUpMeleeState(f.AimedAtTarget, f.Blows).Tick(f.Monster);
        Assert.True(f.Target.Hp < f.Target.MaxHp);
        Assert.Equal(BrainState.Recover, f.Brain.State);
    }

    // Breaks if a warned attack carries on with no one to attack.
    [Fact]
    public void A_warned_blow_with_no_target_goes_idle()
    {
        var f = new Fixture(EntityKind.HollowWarden);
        f.SetState(BrainState.WindUp);
        new WindUpMeleeState(Fixture.NoTarget, f.Blows).Tick(f.Monster);
        Assert.Equal(BrainState.Idle, f.Brain.State);
    }

    // Breaks if a biter no longer turns with its target while it gapes.
    [Fact]
    public void A_warned_bite_turns_with_its_target()
    {
        var f = new Fixture(EntityKind.GnashingCoffer);
        f.Blows.StartWindUp(f.Monster, f.State.Hero);
        new WindUpBiteState(f.AimedAtTarget, f.Blows).Tick(f.Monster);
        Assert.True(f.Monster.IsFacing(f.Target.Pos, f.Type.StrikeHalfAngle));
    }

    // Breaks if a biter stands and recovers after a bite rather than going straight after its target.
    [Fact]
    public void A_bite_goes_straight_back_to_closing_in()
    {
        var f = new Fixture(EntityKind.GnashingCoffer);
        f.SetState(BrainState.WindUp);
        new WindUpBiteState(f.AimedAtTarget, f.Blows).Tick(f.Monster);
        Assert.Equal(BrainState.Approach, f.Brain.State);
    }

    // Breaks if the ball is thrown at the hero rather than the target.
    [Fact]
    public void A_warned_throw_launches_at_its_target()
    {
        var f = new Fixture(EntityKind.CinderShade, NoticeDistance);
        f.SetState(BrainState.WindUp);
        new WindUpFireballState(f.AimedAtTarget, f.Fireballs).Tick(f.Monster);
        var ball = Assert.Single(f.Fireballs.Items);
        Assert.Equal((f.Target.Pos.X, BrainState.Approach), (ball.Result.Impact.X, f.Brain.State));
    }

    // Breaks if a lit fuse asks for a target, and so goes out when there is none.
    [Fact]
    public void A_lit_fuse_runs_out_with_no_target()
    {
        var f = new Fixture(EntityKind.EmberWisp);
        f.SetState(BrainState.WindUp);
        new WindUpExplosionState(Fixture.NoTarget, f.State, f.Damage).Tick(f.Monster);
        Assert.Equal(BrainState.Dead, f.Brain.State);
    }

    // Breaks if a thrower with a clear throw walks on instead of gathering a ball.
    [Fact]
    public void A_thrower_with_a_clear_throw_winds_up()
    {
        var f = new Fixture(EntityKind.CinderShade, NoticeDistance);
        f.SetState(BrainState.Approach);
        new ThrowerApproachState(f.AimedAtTarget, f.State, f.Footing, f.Crowd, f.Blows).Tick(f.Monster);
        Assert.Equal(BrainState.WindUp, f.Brain.State);
    }

    // Breaks if a hopper stays on the ground, or hops towards the hero.
    [Fact]
    public void A_hop_approach_hops_towards_its_target()
    {
        var f = new Fixture(EntityKind.GnashingCoffer, NoticeDistance);
        f.SetState(BrainState.Approach);
        new HopApproachState(f.AimedAtTarget, f.State, f.Crowd, f.Blows).Tick(f.Monster);
        Assert.True(f.Monster.Pos.X > MonsterX && f.Monster.Pos.Y > 0f);
    }

    // Breaks if a burster in reach does not light its fuse.
    [Fact]
    public void A_burst_approach_in_reach_lights_its_fuse()
    {
        var f = new Fixture(EntityKind.EmberWisp);
        f.SetState(BrainState.Approach);
        new BurstApproachState(f.AimedAtTarget, f.State, f.Crowd, f.Blows).Tick(f.Monster);
        Assert.Equal(BrainState.WindUp, f.Brain.State);
    }

    // Breaks if recovering ends early or never.
    [Theory]
    [InlineData(1, BrainState.Recover)]
    [InlineData(0, BrainState.Approach)]
    public void Recovering_lasts_as_long_as_the_cooldown(int cooldown, BrainState after)
    {
        var f = new Fixture(EntityKind.HollowWarden);
        f.SetState(BrainState.Recover);
        f.Brain.StartCooldown(cooldown);
        new RecoverState(f.AimedAtTarget).Tick(f.Monster);
        Assert.Equal(after, f.Brain.State);
    }

    // Breaks if waking asks for a target, or ends before its time.
    [Theory]
    [InlineData(1, BrainState.Waking)]
    [InlineData(0, BrainState.Approach)]
    public void Waking_lasts_as_long_as_the_cooldown_with_no_target(int cooldown, BrainState after)
    {
        var f = new Fixture(EntityKind.GnashingCoffer);
        f.SetState(BrainState.Waking);
        f.Brain.StartCooldown(cooldown);
        new WakingState(Fixture.NoTarget).Tick(f.Monster);
        Assert.Equal(after, f.Brain.State);
    }

    static HomeGroundApproachState HomeApproach(Fixture f) => new(f.AimedAtTarget, f.State, f.Footing, f.Crowd, f.Blows);

    // Breaks if a creature with somewhere to heal goes on after its target.
    [Fact]
    public void A_home_ground_approach_runs_for_its_refuge()
    {
        var f = new Fixture(EntityKind.SlagCrawler, NoticeDistance);
        f.SetState(BrainState.Approach);
        f.Brain.TakeRefuge(new Vec3(MonsterX - NoticeDistance, 0f, Row));
        HomeApproach(f).Tick(f.Monster);
        Assert.True(f.Monster.Pos.X < MonsterX);
    }

    // Breaks if a fleeing creature stands out its cooldown, or waits a tick before it sets off.
    [Fact]
    public void A_fleeing_creature_sets_off_in_the_tick_it_stops_recovering()
    {
        var f = new Fixture(EntityKind.SlagCrawler, NoticeDistance);
        f.SetState(BrainState.Recover);
        f.Brain.StartCooldown(f.Type.AttackCooldown);
        f.Brain.TakeRefuge(new Vec3(MonsterX - NoticeDistance, 0f, Row));
        new HomeGroundRecoverState(f.AimedAtTarget, HomeApproach(f)).Tick(f.Monster);
        Assert.Equal(BrainState.Approach, f.Brain.State);
        Assert.True(f.Monster.Pos.X < MonsterX);
    }

    // Breaks if a state is missing and the creature silently does nothing.
    [Fact]
    public void A_behaviour_without_a_state_throws_and_names_it()
    {
        var f = new Fixture(EntityKind.Banshee);
        f.SetState(BrainState.Recover);
        var behaviour = new CreatureBehaviour(new IdleState(f.AimedAtTarget, f.Awareness));
        var error = Assert.Throws<InvalidOperationException>(() => behaviour.Tick(f.Monster));
        Assert.Contains(nameof(BrainState.Recover), error.Message);
    }

    // Breaks if one of two states of the same kind silently wins.
    [Fact]
    public void A_behaviour_given_a_state_twice_throws()
    {
        var f = new Fixture(EntityKind.Banshee);
        var error = Assert.Throws<ArgumentException>(() => new CreatureBehaviour(new RecoverState(f.AimedAtTarget), new RecoverState(f.AimedAtTarget)));
        Assert.Equal("states", error.ParamName);
    }

    static BehaviourTable ProductionTable(Fixture f) => new(f.State, f.Events, f.Footing, f.Awareness, f.Crowd, f.Damage, f.Fireballs);

    // Breaks if a way of fighting loses a state, or gains one it never uses.
    [Theory]
    [InlineData(EntityKind.Banshee, new[] { BrainState.Idle, BrainState.Approach, BrainState.Attack })]
    [InlineData(EntityKind.HollowWarden, new[] { BrainState.Idle, BrainState.Approach, BrainState.WindUp, BrainState.Recover })]
    [InlineData(EntityKind.CinderShade, new[] { BrainState.Idle, BrainState.Approach, BrainState.WindUp })]
    [InlineData(EntityKind.GnashingCoffer, new[] { BrainState.Idle, BrainState.Approach, BrainState.WindUp, BrainState.Waking })]
    [InlineData(EntityKind.EmberWisp, new[] { BrainState.Idle, BrainState.Approach, BrainState.WindUp })]
    [InlineData(EntityKind.SlagCrawler, new[] { BrainState.Idle, BrainState.Approach, BrainState.WindUp, BrainState.Recover })]
    public void A_behaviour_has_exactly_the_states_of_its_way_of_fighting(EntityKind kind, BrainState[] states)
    {
        var f = new Fixture(kind);
        var behaviour = ProductionTable(f).For(f.Monster);
        var found = Enum.GetValues<BrainState>().Where(state =>
        {
            f.SetState(state);
            return Record.Exception(() => behaviour.StateFor(f.Monster)) == null;
        });
        Assert.Equal(states.Order(), found);
    }

    // Breaks if a way of fighting gets an idle of its own, written apart from the shared one.
    [Theory]
    [InlineData(EntityKind.Banshee)]
    [InlineData(EntityKind.HollowWarden)]
    [InlineData(EntityKind.CinderShade)]
    [InlineData(EntityKind.GnashingCoffer)]
    [InlineData(EntityKind.EmberWisp)]
    [InlineData(EntityKind.SlagCrawler)]
    public void Every_idle_is_the_shared_idle_or_a_variant_of_it(EntityKind kind)
    {
        var f = new Fixture(kind);
        Assert.IsAssignableFrom<IdleState>(ProductionTable(f).For(f.Monster).StateFor(f.Monster));
    }

    // Breaks if a state moves to the wrong place in the crowd's order, or an approach stops being ordered by its path.
    [Theory]
    [InlineData(EntityKind.Banshee, BrainState.Idle, CrowdMovePriority.Idle, false)]
    [InlineData(EntityKind.Banshee, BrainState.Approach, CrowdMovePriority.Walking, true)]
    [InlineData(EntityKind.Banshee, BrainState.Attack, CrowdMovePriority.Busy, false)]
    [InlineData(EntityKind.HollowWarden, BrainState.WindUp, CrowdMovePriority.Busy, false)]
    [InlineData(EntityKind.HollowWarden, BrainState.Recover, CrowdMovePriority.Busy, false)]
    [InlineData(EntityKind.GnashingCoffer, BrainState.Waking, CrowdMovePriority.Busy, false)]
    public void A_state_says_where_it_comes_in_the_crowd(EntityKind kind, BrainState state, CrowdMovePriority priority, bool followsPath)
    {
        var f = new Fixture(kind);
        f.SetState(state);
        var doing = ProductionTable(f).For(f.Monster).StateFor(f.Monster);
        Assert.Equal((priority, followsPath), (doing.CrowdMovePriority, doing.FollowsPath));
    }

    // Breaks if a dead creature has a state to be ticked or ranked by.
    [Fact]
    public void A_dead_creature_has_no_state()
    {
        var f = new Fixture(EntityKind.Banshee);
        f.SetState(BrainState.Dead);
        var error = Assert.Throws<InvalidOperationException>(() => ProductionTable(f).For(f.Monster).StateFor(f.Monster));
        Assert.Contains(nameof(BrainState.Dead), error.Message);
    }

    // Breaks if creatures of one kind stop sharing a behaviour, or sharing it makes one's state the other's.
    [Fact]
    public void Creatures_of_one_kind_share_a_behaviour_and_keep_their_own_state()
    {
        var f = new Fixture(EntityKind.Banshee);
        var table = ProductionTable(f);
        f.SetState(BrainState.Attack);
        var behaviour = table.For(f.Monster);
        Assert.Same(behaviour, table.For(f.Target));
        Assert.NotSame(behaviour.StateFor(f.Monster), behaviour.StateFor(f.Target));
        Assert.Equal((BrainState.Attack, BrainState.Idle), (f.Brain.State, f.Target.Brain!.State));
    }

    // Breaks if a shared state or behaviour keeps a creature, its brain or a number of its own.
    [Fact]
    public void No_state_or_behaviour_holds_a_creatures_data()
    {
        var shared = typeof(CreatureState).Assembly.GetTypes()
            .Where(type => type.IsAssignableTo(typeof(CreatureState)) || type.IsAssignableTo(typeof(CreatureBehaviour)));
        var held = shared.SelectMany(type => type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
            .Where(field => field.FieldType.IsValueType || field.FieldType == typeof(Entity) || field.FieldType == typeof(Brain));
        Assert.Empty(held);
    }

    // Breaks if the hero stops being who a monster goes for.
    [Fact]
    public void A_monsters_target_is_the_hero()
    {
        var f = new Fixture(EntityKind.Banshee);
        Assert.True(new HeroTargetLookup(f.State).TryGet(f.Monster, out var target));
        Assert.Same(f.State.Hero, target);
    }
}
