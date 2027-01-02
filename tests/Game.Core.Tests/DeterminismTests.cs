using Game.Core.Entities;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests;

public class DeterminismTests
{
    static World Make(ulong seed) => TestWorlds.World(
        TestWorlds.Map(TestWorlds.OpenRoom(24, 8)),
        new Vec3(2.5f, 0f, 4.5f), seed,
        banshees: new[] { new Vec3(12.5f, 0.5f, 3.5f), new Vec3(14.5f, 0.5f, 6.5f), new Vec3(18.5f, 0.5f, 2.5f) },
        chests: [new Vec3(5.5f, 0f, 1.5f)]);

    /// <summary>A fixed list of commands by tick.</summary>
    static readonly (int Tick, Command Cmd)[] Script =
    {
        (0, new MoveTo(new Vec3(6.5f, 0f, 4.5f))),
        (40, new OpenChest(EntityId.From(1))),
        (120, new SelectWeapon(WeaponKind.Fireball)),
        (125, new Attack(new Vec3(12.5f, 0f, 3.5f))),
        (200, new SelectWeapon(WeaponKind.Melee)),
        (205, new Attack(EntityId.From(2))),
        (400, new Attack(EntityId.From(3))),
        (700, new MoveTo(new Vec3(3.5f, 0f, 6.5f))),
    };

    static List<ulong> Play(ulong seed, int ticks)
    {
        var w = Make(seed);
        var hashes = new List<ulong>();
        for (int t = 0; t < ticks; t++)
        {
            foreach (var s in Script.Where(s => s.Tick == t)) w.Submit(s.Cmd);
            w.Tick();
            hashes.Add(w.StateHash());
        }
        return hashes;
    }

    [Fact]
    public void Same_seed_and_commands_give_the_same_state_on_every_tick()
    {
        var a = Play(42, 900);
        var b = Play(42, 900);
        Assert.Equal(a, b);
    }

    [Fact]
    public void The_scripted_fight_actually_does_something()
    {
        var w = Make(42);
        for (int t = 0; t < 900; t++)
        {
            foreach (var s in Script.Where(s => s.Tick == t)) w.Submit(s.Cmd);
            w.Tick();
        }
        var events = w.DrainEvents();
        Assert.Contains(events, e => e.Kind == EventKind.EntityDamaged && e.EntityId != w.Hero.Id && e.OtherId == w.Hero.Id); // the hero hurt a banshee
        Assert.Contains(events, e => e.Kind == EventKind.EntityDamaged && e.EntityId == w.Hero.Id);                  // and a banshee hurt the hero
        Assert.Contains(events, e => e.Kind == EventKind.ChestOpened);
        Assert.Contains(events, e => e.Kind == EventKind.FireballLaunched);
    }

    static List<int> DamageRolls(ulong seed)
    {
        var w = Make(seed);
        var rolls = new List<int>();
        for (int t = 0; t < 900; t++)
        {
            foreach (var s in Script.Where(s => s.Tick == t)) w.Submit(s.Cmd);
            w.Tick();
            rolls.AddRange(w.DrainEvents().Where(e => e.Kind == EventKind.EntityDamaged).Select(e => e.Amount));
        }
        return rolls;
    }

    [Fact]
    public void A_different_seed_changes_the_damage_dealt()
    {
        // Compares what happened in the fight, not the hash (the hash contains the seed itself).
        var a = DamageRolls(42);
        Assert.True(a.Count >= 8, "the script should produce a real fight");
        Assert.Equal(a, DamageRolls(42));
        Assert.NotEqual(a, DamageRolls(43));
    }

    [Fact]
    public void Randomness_comes_only_from_the_seed()
    {
        var a = new Rng(7); var b = new Rng(7);
        for (int i = 0; i < 100; i++) Assert.Equal(a.NextInt(0, 1000), b.NextInt(0, 1000));
        Assert.NotEqual(new Rng(7).NextInt(0, int.MaxValue), new Rng(8).NextInt(0, int.MaxValue));
    }
}
