using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.State;
using Game.Core.Tests.Heroes;
using Game.Core.Tests.Support;
using Xunit;
using static Game.Core.Tests.Support.TestWorlds;

namespace Game.Core.Tests;

/// <summary>Once the game is won or lost, everyone stops: no creature acts and nothing does damage.</summary>
public class GameEndStopsTests
{
    const int RoomWidth = 24, RoomDepth = 12;
    const int ManyTicks = GameConfig.TickRate * 60;
    static readonly Vec3 _hero = new(6.5f, 0f, 5.5f);
    static readonly Vec3 _chest = new(7.5f, 0f, 5.5f);

    static Vec3 FromHero(float east, float south = 0f) => new(_hero.X + east, 0f, _hero.Z + south);

    /// <summary>A goal chest beside him, and one of each kind that walks the floor, near enough to act on him.</summary>
    static World Crowded() => new(new WorldSetup(Map(OpenRoom(RoomWidth, RoomDepth)), 1, _hero,
        [
            new(EntityKind.Banshee, FromHero(-1f)),
            new(EntityKind.Banshee, FromHero(-6f)),
            new(EntityKind.HollowWarden, FromHero(0f, 1f)),
            new(EntityKind.GnashingCoffer, FromHero(0f, -1f)),
            new(EntityKind.EmberWisp, FromHero(0.8f, 0.8f)),
            new(EntityKind.CinderShade, FromHero(6f)),
        ],
        [_chest], PinnedRunTests.FrozenBalance())
    { GoalChest = 0 });

    static Entity One(World w, EntityKind kind) => w.Entities.First(e => e.Kind == kind);

    static object[] WorldSnapshot(World w) =>
        w.Entities.Select(e => (object)(e.Id, e.Pos, e.Facing, e.Hp, e.Cooldown, e.Brain?.State, e.Brain?.HopTick, e.IsOpened)).ToArray();

    // Breaks if anything still moves, turns, strikes, bursts or hurts once the game has ended; the fight is caught in mid-swing.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nothing_moves_or_does_anything_once_the_game_has_ended(bool heroWins)
    {
        var w = Crowded();
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(One(w, EntityKind.CinderShade).Id));
        Advance(w, ManyTicks, x => One(x, EntityKind.EmberWisp).Brain!.State == BrainState.WindUp && x.Fireballs.Count > 0);
        Assert.NotEmpty(w.Fireballs);
        if (heroWins)
        {
            w.Submit(new OpenChest(One(w, EntityKind.Chest).Id));
            Advance(w, ManyTicks, x => x.Outcome != WorldOutcome.Playing);
        }
        else w.Hero.LoseHp(w.Hero.MaxHp);
        Assert.Equal(heroWins ? WorldOutcome.LevelCleared : WorldOutcome.HeroDead, w.Outcome);
        var ended = WorldSnapshot(w);
        w.DrainEvents();

        var events = Run(w, GameConfig.TickRate * 10);

        Assert.Empty(events);
        Assert.Equal(ended, WorldSnapshot(w));
    }

    // Breaks if a coffer caught winding up still takes its bite after the win.
    [Fact]
    public void A_coffer_winding_up_never_bites_after_the_win()
    {
        var w = WinningTests.WithGoal(EntityKind.GnashingCoffer, new Vec3(4.5f, 0f, 4.5f));
        var coffer = One(w, EntityKind.GnashingCoffer);
        Advance(w, ManyTicks, _ => coffer.Brain!.State == BrainState.WindUp);
        Assert.Equal(BrainState.WindUp, coffer.Brain!.State);
        WinningTests.Open(w);
        int hp = w.Hero.Hp;

        Run(w, ManyTicks);

        Assert.Equal(hp, w.Hero.Hp);
        Assert.Equal(BrainState.WindUp, coffer.Brain.State);
    }

    // Breaks if a lit fuse runs out after the game has ended: the burst would hurt whoever stands by, monsters too.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_lit_fuse_never_goes_off_after_the_game_ends(bool heroWins)
    {
        var w = new World(new WorldSetup(Map(OpenRoom(RoomWidth, RoomDepth)), 1, _hero,
            [new(EntityKind.EmberWisp, FromHero(-1f)), new(EntityKind.GnashingCoffer, FromHero(-2f))], [_chest], PinnedRunTests.FrozenBalance())
        { GoalChest = 0 });
        var wisp = One(w, EntityKind.EmberWisp);
        var bystander = One(w, EntityKind.GnashingCoffer);
        Advance(w, ManyTicks, _ => wisp.Brain!.State == BrainState.WindUp);
        Assert.Equal(BrainState.WindUp, wisp.Brain!.State);
        if (heroWins) WinningTests.Open(w);
        else w.Hero.LoseHp(w.Hero.MaxHp);
        w.DrainEvents();

        var events = Run(w, ManyTicks);

        Assert.DoesNotContain(events, e => e.Kind is EventKind.Burst or EventKind.EntityDamaged);
        Assert.Equal(bystander.MaxHp, bystander.Hp);
    }

    // Breaks if a monster ranked after the one that kills him still gets its blow in on the same tick.
    [Fact]
    public void A_monster_due_to_strike_after_the_killing_blow_does_not_strike()
    {
        var w = World(Map(OpenRoom(RoomWidth, RoomDepth)), _hero, banshees: [FromHero(-1f), FromHero(1f)]);
        Advance(w, ManyTicks, x => x.Entities.Skip(1).All(e => e.Brain!.State == BrainState.Attack && e.Cooldown == 0));
        // Both have struck once and wait out the same cooldown, so their next blows are due on one tick.
        Advance(w, ManyTicks, x => x.Entities.Skip(1).All(e => e.Cooldown == 1));
        w.Hero.LoseHp(w.Hero.Hp - 1);
        w.DrainEvents();

        var events = Run(w, 1);

        Assert.Single(events, e => e.Kind == EventKind.EnemyAttack);
        Assert.Equal(WorldOutcome.HeroDead, w.Outcome);
    }

    // Breaks if his ball, due on the tick a bite kills him, still lands and hurts.
    [Fact]
    public void His_ball_due_on_the_tick_he_dies_does_not_land()
    {
        var target = FromHero(0f, 4f);
        World Duel() => new(new WorldSetup(Map(OpenRoom(RoomWidth, RoomDepth)), 1, _hero,
            [new(EntityKind.Banshee, FromHero(-1f)), new(EntityKind.GnashingCoffer, target)], [], PinnedRunTests.FrozenBalance()));
        static int NextBite(World w)
        {
            Advance(w, ManyTicks, x => x.Hero.Hp < x.Hero.MaxHp);
            return w.TickCount + PinnedRunTests.FrozenBalance().EnemyOf(EntityKind.Banshee).AttackCooldown;
        }
        void Throw(World w)
        {
            w.Submit(new SelectWeapon(WeaponKind.Fireball));
            w.Submit(new Attack(target));
        }
        var rehearsal = Duel();
        Throw(rehearsal);
        Advance(rehearsal, ManyTicks, x => x.DrainEvents().Any(e => e.Kind == EventKind.FireballLanded));
        int ticksToLand = rehearsal.TickCount;
        var w = Duel();
        int bite = NextBite(w);
        Advance(w, bite - ticksToLand - w.TickCount);
        Throw(w);
        Advance(w, bite - 1 - w.TickCount);
        w.Hero.LoseHp(w.Hero.Hp - 1);
        w.DrainEvents();

        var events = Run(w, 1);

        Assert.Equal(WorldOutcome.HeroDead, w.Outcome);
        Assert.DoesNotContain(events, e => e.Kind == EventKind.FireballLanded);
        var coffer = One(w, EntityKind.GnashingCoffer);
        Assert.Equal(coffer.MaxHp, coffer.Hp);
    }

    static (int Ticks, ulong States, ulong Events) PlayToEnd(World w, int? openChestAtTick)
    {
        Fnv1a states = new(), events = new();
        while (w.Outcome == WorldOutcome.Playing && w.TickCount < ManyTicks)
        {
            if (w.TickCount == openChestAtTick) Assert.True(w.Submit(new OpenChest(One(w, EntityKind.Chest).Id)).Accepted);
            w.Tick();
            if (w.Outcome == WorldOutcome.Playing) states.Mix(w.StateHash());
            foreach (var e in w.DrainEvents())
            {
                events.Mix((ulong)e.Tick); events.Mix((ulong)e.Kind); events.Mix((ulong)e.EntityId); events.Mix((ulong)e.OtherId);
                events.Mix(e.Pos.X); events.Mix(e.Pos.Y); events.Mix(e.Pos.Z); events.Mix((ulong)e.Amount);
                if (e.Kind == EventKind.LevelCleared || (e.Kind == EventKind.EntityDied && e.EntityId == w.Hero.Id)) return (w.TickCount, states.Value, events.Value);
            }
        }
        throw new InvalidOperationException($"the game did not end in {ManyTicks} ticks");
    }

    // The values were taken before the end of the game was checked in one place. Breaks if anything before the ending tick changes, or
    // any event up to the one that ends the game.
    [Theory]
    [InlineData(true, 91, 8442665321442945126UL, 16995849895868438075UL)]
    [InlineData(false, 794, 4277192890515603672UL, 323930503025344009UL)]
    public void A_seed_plays_the_same_up_to_the_tick_the_game_ends(bool heroWins, int ticks, ulong states, ulong events)
    {
        var w = Crowded();
        int? openChestAtTick = null;
        if (heroWins)
        {
            // He fights a while, then takes the goal chest with monsters still about him.
            w.Submit(new SelectWeapon(WeaponKind.Fireball));
            w.Submit(new Attack(One(w, EntityKind.CinderShade).Id));
            openChestAtTick = GameConfig.TickRate * 3;
        }

        Assert.Equal((ticks, states, events), PlayToEnd(w, openChestAtTick));
    }

    static IEnumerable<string> ClassesAskingInPlay()
    {
        var asks = new[] { nameof(WorldState.HeroInPlay), nameof(WorldState.Outcome), nameof(WorldState.LevelCleared) }
            .Select(name => typeof(WorldState).GetProperty(name)!.GetMethod!.MetadataToken).ToHashSet();
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        const byte Call = 0x28, CallVirtual = 0x6F;
        var found = new SortedSet<string>();
        foreach (var type in typeof(World).Assembly.GetTypes())
        {
            var outermost = type;
            while (outermost.DeclaringType != null) outermost = outermost.DeclaringType; // a lambda or iterator is its class's
            foreach (var method in type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared)))
            {
                var code = method.GetMethodBody()?.GetILAsByteArray() ?? [];
                for (int i = 0; i + sizeof(int) < code.Length; i++)
                    if ((code[i] is Call or CallVirtual) && asks.Contains(BitConverter.ToInt32(code, i + 1))) found.Add(outermost.Name);
            }
        }
        return found;
    }

    // Breaks if a behaviour, or anything else that takes part in a tick, asks for itself whether the game is still on. World asks for all
    // of them; HeroOrders refuses orders; the hash and WorldState hold the answer.
    [Fact]
    public void Only_the_world_asks_during_a_tick_whether_the_game_is_on() =>
        Assert.Equal(["HeroOrders", nameof(StateHasher), nameof(Game.Core.World), nameof(WorldState)], ClassesAskingInPlay());
}
