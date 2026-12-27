using System.Collections.Generic;
using System.Linq;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests;

public class SpawnRollTests
{
    const int All = 100, None = 0;
    /// <summary>Seeds enough that a rule broken for some of them shows.</summary>
    const int SeedsTried = 50;

    /// <summary>Monsters of one kind, each at its own place so that they can be told apart.</summary>
    static EnemyPlacement[] Crowd(EntityKind kind, int count) =>
        Enumerable.Range(0, count).Select(i => new EnemyPlacement(kind, new Vec3(i, 0, 0))).ToArray();

    static IEnumerable<ulong> Seeds => Enumerable.Range(1, SeedsTried).Select(seed => (ulong)seed);

    [Fact]
    public void Every_monster_turns_up_at_a_hundred_percent()
    {
        var placed = Crowd(EntityKind.Banshee, 20);
        Assert.All(Seeds, seed => Assert.Equal(placed, SpawnRoll.Choose(placed, All, seed)));
    }

    // Breaks if a map can lose the only monster of a kind.
    [Fact]
    public void The_only_monster_of_its_kind_turns_up_even_at_no_percent()
    {
        EnemyPlacement[] placed = [.. Crowd(EntityKind.Banshee, 3), .. Crowd(EntityKind.HollowWarden, 1), .. Crowd(EntityKind.CinderShade, 1)];
        Assert.All(Seeds, seed => Assert.Equal(placed.Skip(3), SpawnRoll.Choose(placed, None, seed)));
    }

    // Breaks if a monster marked always there is left to chance.
    [Fact]
    public void A_monster_marked_always_is_there_whatever_the_chance()
    {
        var marked = new EnemyPlacement(EntityKind.Banshee, new Vec3(3, 0, 0), Always: true);
        EnemyPlacement[] placed = [.. Crowd(EntityKind.Banshee, 2), marked];
        Assert.All(Seeds, seed => Assert.Equal([marked], SpawnRoll.Choose(placed, None, seed)));
    }

    [Fact]
    public void The_same_seed_gives_the_same_monsters()
    {
        var placed = Crowd(EntityKind.Banshee, 40);
        Assert.Equal(SpawnRoll.Choose(placed, 50, 9), SpawnRoll.Choose(placed, 50, 9));
    }

    // Breaks if the seed is not used, so every run of a map is the same.
    [Fact]
    public void Another_seed_can_give_other_monsters()
    {
        var placed = Crowd(EntityKind.Banshee, 40);
        Assert.NotEqual(SpawnRoll.Choose(placed, 50, 1), SpawnRoll.Choose(placed, 50, 2));
    }

    // Breaks if the chance is turned round, or is not the one given. 1000 monsters: the share is within 5 of the chance.
    [Theory]
    [InlineData(60)]
    [InlineData(80)]
    public void About_the_given_share_turns_up(int percent)
    {
        int present = SpawnRoll.Choose(Crowd(EntityKind.Banshee, 1000), percent, 3).Count;
        Assert.InRange(present, percent * 10 - 50, percent * 10 + 50);
    }

    // Breaks if a harder difficulty can take away a monster an easier one had, on the same seed.
    [Fact]
    public void A_higher_chance_keeps_every_monster_of_a_lower_one()
    {
        var placed = Crowd(EntityKind.Banshee, 30);
        Assert.All(Seeds, seed => Assert.Subset(SpawnRoll.Choose(placed, 80, seed).ToHashSet(), SpawnRoll.Choose(placed, 60, seed).ToHashSet()));
    }
}
