using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests;

/// <summary>
/// One long scripted run through every enemy behaviour, with a fingerprint of every tick's state and every event pinned. It catches a
/// change that two runs of the same build cannot (see <see cref="DeterminismTests"/>): a different tick order, random draw order,
/// event order, entity id or hash order. A change of the game's rules moves the pins on purpose; a refactoring must not.
/// <para>
/// The pinned state is not <see cref="World.StateHash"/>. That takes each facing to the last bit, and a facing comes from the C
/// library's atan2, which differs by that bit between versions (glibc 2.39 and 2.43). So the run is fingerprinted here: what StateHash
/// mixes, in its order, with the facing rounded and everything else exact. On each tick the same fingerprint with the facing exact
/// must equal StateHash, so what StateHash mixes is still checked, on whatever library the test runs on.
/// </para>
/// </summary>
public class PinnedRunTests
{
    const string BalanceResource = "levels/pinned-balance.cfg";

    /// <summary>
    /// The pinned facing is in steps of this, in radians: far above the last-bit difference between C libraries (under a millionth),
    /// far below any turn the game makes. Smaller and two libraries are likelier to round one facing to different steps.
    /// </summary>
    const float FacingStep = 0.001f;

    /// <summary>The pinned fingerprints, captured by running these tests against the World from before it was split up.</summary>
    const ulong PinnedStates = 5720630832447130409UL;
    const ulong PinnedEvents = 5203273668699793844UL;
    const int PinnedTicks = 1729;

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

    /// <summary>
    /// The world's random stream, which only its state hash shows. Found by its type among the world's fields and theirs, so that where
    /// the world keeps it does not matter.
    /// </summary>
    static Rng RngOf(World world)
    {
        static IEnumerable<object> FieldsOf(object holder) => holder.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Select(field => field.GetValue(holder)).OfType<object>();

        var own = FieldsOf(world).ToList();
        return own.OfType<Rng>().Concat(own.SelectMany(FieldsOf).OfType<Rng>()).Distinct().Single();
    }

    /// <summary>What <see cref="World.StateHash"/> mixes, in its order, with each facing passed through <paramref name="facing"/>.</summary>
    static ulong Fingerprint(World w, ulong rngState, Func<float, float> facing)
    {
        var hash = new Fnv1a();
        hash.Mix((ulong)w.TickCount); hash.Mix(rngState);
        foreach (var e in w.Entities)
        {
            var control = e.Control;
            hash.Mix((ulong)e.Id); hash.Mix((ulong)e.Kind); hash.Mix((ulong)e.Hp); hash.Mix((ulong)e.Cooldown);
            hash.Mix(e.Pos.X); hash.Mix(e.Pos.Y); hash.Mix(e.Pos.Z); hash.Mix(facing(e.Facing));
            hash.Mix((ulong)(e.Brain?.State ?? BrainState.Idle)); hash.Mix((ulong)(e.Brain?.HopTick ?? 0));
            hash.Mix((ulong)(control?.Order ?? CommandOrder.None));
            hash.Mix((ulong)((control?.OrderTargetId ?? HeroControl.NoTarget) + 1));
            hash.Mix((ulong)(control?.Weapon ?? default));
            hash.Mix((ulong)(control?.CastTicks ?? 0)); hash.Mix((ulong)((control?.CastTargetId ?? HeroControl.NoTarget) + 1));
            hash.Mix(control?.CastPoint?.X ?? 0f); hash.Mix(control?.CastPoint?.Z ?? 0f);
            hash.Mix(e.Loadout.TorchLit ? 1UL : 0UL);
            var items = e.Loadout.Items;
            for (int slot = 0; slot < items.Count; slot++)
                if (slot != (int)EquipSlot.Charm || items[slot] != TypeTables.NoItem) hash.Mix((ulong)items[slot]);
            if (e.Brain?.Refuge is Vec3 refuge) { hash.Mix(refuge.X); hash.Mix(refuge.Z); }
            hash.Mix(e.IsOpened ? 1UL : 0UL); hash.Mix((ulong)(e.Walker?.Index ?? 0)); hash.Mix((ulong)(e.Walker?.Count ?? 0));
        }
        foreach (var f in w.Fireballs) { hash.Mix((ulong)f.OwnerId); hash.Mix((ulong)f.Age); hash.Mix(f.Result.Impact.X); hash.Mix(f.Result.Impact.Z); }
        foreach (var item in w.Pickups) { hash.Mix((ulong)item.Id); hash.Mix((ulong)item.Kind); hash.Mix(item.Pos.X); hash.Mix(item.Pos.Z); }
        return hash.Value;
    }

    /// <summary>The world, the run's fingerprints so far, and everything that happened in it.</summary>
    sealed class Run
    {
        Fnv1a _states = new(), _events = new();
        Rng? _rng;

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
        /// <summary>The first tick on which <see cref="Game.Core.World.StateHash"/> was not the fingerprint of the same state; null if none.</summary>
        public int? FirstHashMismatch { get; private set; }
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
            _rng ??= RngOf(World);
            if (Fingerprint(World, _rng.State, facing => facing) != World.StateHash()) FirstHashMismatch ??= World.TickCount;
            _states.Mix(Fingerprint(World, _rng.State, facing => MathF.Round(facing / FacingStep)));
            foreach (var e in World.DrainEvents())
            {
                Events.Add(e);
                _events.Mix((ulong)e.Tick); _events.Mix((ulong)e.Kind); _events.Mix((ulong)e.EntityId); _events.Mix((ulong)e.OtherId);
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
        run.Events.Where(e => e.Kind == kind && run.World.Entities[e.EntityId].Kind == by);

    static bool Hurt(Run run, EntityKind victim, EntityKind by) =>
        run.Events.Any(e => e.Kind == EventKind.EntityDamaged && run.World.Entities[e.EntityId].Kind == victim && run.World.Entities[e.OtherId].Kind == by);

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

    // Breaks if any tick's state differs: the rules, the order things happen in, the random draws or what the hash mixes.
    [Fact]
    public void Every_tick_of_the_pinned_run_has_its_pinned_state()
    {
        var run = Play();
        Assert.Equal((PinnedTicks, PinnedStates), (run.World.TickCount, run.States));
    }

    // Breaks if StateHash mixes another field, drops one or changes their order.
    [Fact]
    public void The_state_hash_mixes_its_pinned_fields_in_their_order_on_every_tick() => Assert.Null(Play().FirstHashMismatch);

    // Breaks if an event is added, lost, changed or emitted in another order.
    [Fact]
    public void The_pinned_run_emits_its_pinned_events()
    {
        var run = Play();
        Assert.Equal(PinnedEvents, run.EventsFingerprint);
    }
}
