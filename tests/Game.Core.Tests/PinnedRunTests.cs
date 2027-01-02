using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests;

/// <summary>
/// One long scripted run through every enemy behaviour, with every tick's <see cref="World.StateHash"/> and every event pinned. It catches a
/// change that two runs of the same build cannot (see <see cref="DeterminismTests"/>): a different tick order, random draw order,
/// event order, entity id or hash order. A change of the game's rules moves the pins on purpose; a refactoring must not.
/// <para>
/// The pins are exact to the last bit of every position and facing, so they also show that the simulation is the same on every
/// platform: CI and a desktop run different C libraries.
/// </para>
/// </summary>
public class PinnedRunTests
{
    /// <summary>What an event with no second thing mixes in, as when ids were plain numbers; changing it moves the pinned event hashes.</summary>
    const int NoOtherId = -1;
    const string BalanceResource = "levels/pinned-balance.cfg";

    /// <summary>
    /// The pinned fingerprints: of every tick's state hash, and of every event. They date from before World was split up and were taken
    /// again, with the state exact, when the simulation stopped using the C library's maths, and again when a fireball aimed beyond range
    /// stopped walking the hero closer: one throw of the run, at the Slag Crawler from 7.8 units, now leaves from where he stands.
    /// </summary>
    const ulong PinnedStates = 2342426182996331690UL;
    const ulong PinnedEvents = 4721288993711490176UL;
    const int PinnedTicks = 1723;

    const ulong Seed = 2026;
    const int HallWidth = 76, HallDepth = 9;
    /// <summary>The lava pool at the far (east) end, where the Slag Crawler lives.</summary>
    const int LavaWest = 71;
    const float Row = 4.5f;

    static Vec3 At(float x, float z = Row) => new(x, 0f, z);

    static string[] Hall()
    {
        var rows = new string[HallDepth];
        for (int z = 0; z < HallDepth; z++)
            rows[z] = z == 0 || z == HallDepth - 1
                ? new string('#', HallWidth)
                : "#" + new string('.', LavaWest - 1) + new string('~', HallWidth - LavaWest - 1) + "#";
        return rows;
    }

    static Balance FrozenBalance()
    {
        using var stream = typeof(PinnedRunTests).Assembly.GetManifestResourceStream(BalanceResource)
            ?? throw new FileNotFoundException($"no embedded resource '{BalanceResource}'", BalanceResource);
        using var reader = new StreamReader(stream);
        return Balance.Parse(reader.ReadToEnd());
    }

    /// <summary>The world, the run's fingerprints so far, and everything that happened in it.</summary>
    sealed class Run
    {
        Fnv1a _states = new(), _events = new();

        public World World { get; } = new(new WorldSetup(TestWorlds.Map(Hall()), Seed, At(2.5f),
            new EnemyPlacement[]
            {
                new(EntityKind.Banshee, At(14.5f, 3.5f)),
                new(EntityKind.Banshee, At(14.5f, 5.5f)),
                new(EntityKind.HollowWarden, At(25.5f)),
                new(EntityKind.GnashingCoffer, At(35.5f)),
                new(EntityKind.EmberWisp, At(45.5f, 3.5f)),
                new(EntityKind.EmberWisp, At(46.5f, 4.5f)),
                new(EntityKind.CinderShade, At(58.5f)),
                new(EntityKind.SlagCrawler, At(70.5f)),
            },
            new[] { At(4.5f, 2.5f) }, FrozenBalance()));

        public List<WorldEvent> Events { get; } = new();
        /// <summary>The highest the coffer has been off the ground, and the most hit points the crawler has got back.</summary>
        public float HighestHop { get; private set; }
        public int Healed { get; private set; }
        public bool SoughtRefuge { get; private set; }

        public ulong States => _states.Value;
        public ulong EventsFingerprint => _events.Value;

        public Entity One(EntityKind kind) => World.Entities.First(e => e.Kind == kind && e.IsAlive);
        public IEnumerable<Entity> All(EntityKind kind) => World.Entities.Where(e => e.Kind == kind);

        public void Submit(Command command) => Assert.True(World.Submit(command).Accepted, $"tick {World.TickCount}: {command} was rejected");

        public void Tick()
        {
            var crawler = World.Entities.Single(e => e.Kind == EntityKind.SlagCrawler);
            int crawlerHp = crawler.Hp;
            World.Tick();
            Healed += Math.Max(0, crawler.Hp - crawlerHp);
            SoughtRefuge |= crawler.Brain!.Refuge.HasValue;
            HighestHop = Math.Max(HighestHop, All(EntityKind.GnashingCoffer).Single().Pos.Y);
            _states.Mix(World.StateHash());
            foreach (var e in World.DrainEvents())
            {
                Events.Add(e);
                _events.Mix((ulong)e.Tick); _events.Mix((ulong)e.Kind); _events.Mix((ulong)e.EntityId.Value);
                // One number, as it was before the two had types: the pins are unchanged.
                _events.Mix((ulong)(e.OtherId?.Value ?? e.PickupId?.Value ?? NoOtherId));
                _events.Mix(e.Pos.X); _events.Mix(e.Pos.Y); _events.Mix(e.Pos.Z); _events.Mix((ulong)e.Amount);
            }
        }

        public void For(int ticks)
        {
            for (int i = 0; i < ticks; i++) Tick();
        }

        public void Until(Func<bool> done)
        {
            int limit = GameConfig.TickRate * 60;
            for (int i = 0; i < limit && !done(); i++) Tick();
            Assert.True(done(), $"tick {World.TickCount}: the script got stuck, hero at {World.Hero.Pos} with {World.Hero.Hp} hp");
        }

        /// <summary>Orders the attack again whenever the last one is used up, until the target is dead.</summary>
        public void Kill(Entity target)
        {
            Until(() =>
            {
                if (target.IsAlive && World.HeroControl.Order == CommandOrder.None && !World.HeroControl.IsCasting && World.HeroControl.Cooldown == 0)
                    Submit(new Attack(target.Id));
                return !target.IsAlive;
            });
        }
    }

    static Run Play()
    {
        var run = new Run();
        var w = run.World;
        // A chest: it drops a potion, which he leaves at full health.
        run.Submit(new ToggleTorch());
        run.Submit(new OpenChest(run.World.Entities.Single(e => e.Kind == EntityKind.Chest).Id));
        run.Until(() => run.Events.Any(e => e.Kind == EventKind.ChestOpened));
        // Two banshees (melee), kept waiting a while so they crowd him.
        run.Submit(new MoveTo(At(10.5f)));
        run.For(GameConfig.TickRate * 4);
        foreach (var banshee in run.All(EntityKind.Banshee).ToList()) run.Kill(banshee);
        // Back for the potion now that he is hurt.
        var potion = w.Pickups.Single();
        run.Submit(new MoveTo(potion.Pos));
        run.Until(() => w.Pickups.Count == 0);
        // The warden (wind-up): let it strike once, then cut it down.
        var warden = run.One(EntityKind.HollowWarden);
        run.Submit(new MoveTo(At(warden.Pos.X - 1.5f)));
        run.Until(() => run.Events.Any(e => e.Kind == EventKind.EntityDamaged && e.EntityId == w.Hero.Id && e.OtherId == warden.Id));
        run.Kill(warden);
        // The coffer (ambush): walk up, let it hop and bite, then kill it.
        var coffer = run.All(EntityKind.GnashingCoffer).Single();
        run.Submit(new MoveTo(At(coffer.Pos.X - 1.2f)));
        run.Until(() => coffer.IsEnemy);
        run.Submit(new MoveTo(At(coffer.Pos.X - 5f)));
        run.Until(() => run.Events.Any(e => e.Kind == EventKind.EntityDamaged && e.EntityId == w.Hero.Id && e.OtherId == coffer.Id));
        run.Kill(coffer);
        // The wisps (burst): a fireball at one wound up and then broken off, then one that lands.
        run.Submit(new SelectWeapon(WeaponKind.Fireball));
        run.Submit(new MoveTo(At(38.5f)));
        run.Until(() => !w.Hero.IsMoving);
        run.Submit(new Attack(At(42.5f)));
        run.Until(() => w.HeroControl.IsCasting);
        run.Submit(new MoveTo(At(40f)));
        run.Until(() => run.All(EntityKind.EmberWisp).All(e => !e.IsAlive) || run.All(EntityKind.EmberWisp).Any(e => e.Brain!.State == BrainState.WindUp));
        run.Until(() => run.All(EntityKind.EmberWisp).Any(e => !e.IsAlive));
        foreach (var wisp in run.All(EntityKind.EmberWisp).Where(e => e.IsAlive).ToList()) run.Kill(wisp);
        // The shade (thrower): let it throw, then burn it.
        var shade = run.One(EntityKind.CinderShade);
        run.Submit(new MoveTo(At(shade.Pos.X - 6.5f)));
        run.Until(() => run.Events.Any(e => e.Kind == EventKind.FireballLaunched && e.EntityId == shade.Id));
        run.For(GameConfig.TickRate * 2);
        run.Kill(shade);
        // A fireball into the side wall.
        run.Until(() => w.HeroControl.Cooldown == 0);
        run.Submit(new Attack(new Vec3(w.Hero.Pos.X, 0f, 0.5f)));
        run.For(GameConfig.TickRate * 2);
        // The crawler (home ground): hurt it badly, stand clear while it heals, then finish it.
        var crawler = run.One(EntityKind.SlagCrawler);
        run.Submit(new SelectWeapon(WeaponKind.Melee));
        run.Submit(new MoveTo(At(crawler.Pos.X - 5f)));
        run.Until(() => crawler.Pos.GroundDistanceTo(w.Hero.Pos) < 2f);
        run.Submit(new Attack(crawler.Id));
        run.Until(() => crawler.Hp * 2 < crawler.MaxHp);
        run.Submit(new MoveTo(At(w.Hero.Pos.X - 6f)));
        run.For(GameConfig.TickRate * 8);
        run.Submit(new SelectWeapon(WeaponKind.Fireball));
        run.Kill(crawler);
        run.For(GameConfig.TickRate);
        return run;
    }

    static IEnumerable<WorldEvent> Of(Run run, EventKind kind, EntityKind by) =>
        run.Events.Where(e => e.Kind == kind && run.World.Entities[e.EntityId.Value].Kind == by);

    static bool Hurt(Run run, EntityKind victim, EntityKind by) =>
        run.Events.Any(e => e.Kind == EventKind.EntityDamaged && run.World.Entities[e.EntityId.Value].Kind == victim && run.World.Entities[e.OtherId!.Value.Value].Kind == by);

    // Breaks if the run stops reaching a behaviour, so that the pins below no longer cover it.
    [Fact]
    public void The_pinned_run_has_every_enemy_behaviour_do_its_own_thing()
    {
        var run = Play();
        Assert.NotEmpty(Of(run, EventKind.EnemyAttack, EntityKind.Banshee));          // melee: a blow without warning
        Assert.NotEmpty(Of(run, EventKind.EnemyWindUp, EntityKind.HollowWarden));     // wind-up: a warning,
        Assert.True(Hurt(run, EntityKind.Hero, EntityKind.HollowWarden));             // and the strike
        Assert.NotEmpty(Of(run, EventKind.FireballLaunched, EntityKind.CinderShade)); // thrower: a throw
        Assert.NotEmpty(Of(run, EventKind.EnemyWoke, EntityKind.GnashingCoffer));     // ambush: it wakes,
        Assert.True(run.HighestHop > 0f);                                             // hops,
        Assert.True(Hurt(run, EntityKind.Hero, EntityKind.GnashingCoffer));           // bites
        Assert.NotEmpty(Of(run, EventKind.ChestOpened, EntityKind.GnashingCoffer));   // and lies open
        Assert.NotEmpty(Of(run, EventKind.Burst, EntityKind.EmberWisp));              // burst
        Assert.True(run.SoughtRefuge);                                                // home ground: it retreats
        Assert.True(run.Healed > 0);                                                  // and heals
    }

    // Breaks if the run stops reaching the hero's fireballs, chests or pickups, so that the pins below no longer cover them.
    [Fact]
    public void The_pinned_run_has_fireballs_a_chest_and_a_pickup()
    {
        var run = Play();
        Assert.NotEmpty(Of(run, EventKind.FireballLaunched, EntityKind.Hero));
        Assert.NotEmpty(Of(run, EventKind.FireballLanded, EntityKind.Hero));
        Assert.NotEmpty(Of(run, EventKind.FireballHitWall, EntityKind.Hero));
        Assert.NotEmpty(Of(run, EventKind.CastCancelled, EntityKind.Hero));
        Assert.NotEmpty(Of(run, EventKind.ChestOpened, EntityKind.Chest));
        Assert.NotEmpty(Of(run, EventKind.PickupDropped, EntityKind.Chest));
        Assert.NotEmpty(Of(run, EventKind.PickupTaken, EntityKind.Hero));
    }

    // Breaks if any tick's state differs: the rules, the order things happen in, the random draws, what the hash mixes or in which order,
    // or a result that depends on the platform.
    [Fact]
    public void Every_tick_of_the_pinned_run_has_its_pinned_state()
    {
        var run = Play();
        Assert.Equal((PinnedTicks, PinnedStates), (run.World.TickCount, run.States));
    }

    // Breaks if an event is added, lost, changed or emitted in another order.
    [Fact]
    public void The_pinned_run_emits_its_pinned_events()
    {
        var run = Play();
        Assert.Equal(PinnedEvents, run.EventsFingerprint);
    }
}
