using System.Collections.Generic;
using System.Linq;
using Game.Core.Balancing;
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
        Assert.All(Seeds, seed => Assert.Equal(placed, SpawnRoll.Choose(placed, All, Difficulty.Medium, seed)));
    }

    // Breaks if a map can lose the only monster of a kind.
    [Fact]
    public void The_only_monster_of_its_kind_turns_up_even_at_no_percent()
    {
        EnemyPlacement[] placed = [.. Crowd(EntityKind.Banshee, 3), .. Crowd(EntityKind.HollowWarden, 1), .. Crowd(EntityKind.CinderShade, 1)];
        Assert.All(Seeds, seed => Assert.Equal(placed.Skip(3), SpawnRoll.Choose(placed, None, Difficulty.Medium, seed)));
    }

    // Breaks if a monster marked always there is left to chance.
    [Fact]
    public void A_monster_marked_always_is_there_whatever_the_chance()
    {
        var marked = new EnemyPlacement(EntityKind.Banshee, new Vec3(3, 0, 0), Always: true);
        EnemyPlacement[] placed = [.. Crowd(EntityKind.Banshee, 2), marked];
        Assert.All(Seeds, seed => Assert.Equal([marked], SpawnRoll.Choose(placed, None, Difficulty.Medium, seed)));
    }

    [Fact]
    public void The_same_seed_gives_the_same_monsters()
    {
        var placed = Crowd(EntityKind.Banshee, 40);
        Assert.Equal(SpawnRoll.Choose(placed, 50, Difficulty.Medium, 9), SpawnRoll.Choose(placed, 50, Difficulty.Medium, 9));
    }

    // Breaks if the seed is not used, so every run of a map is the same.
    [Fact]
    public void Another_seed_can_give_other_monsters()
    {
        var placed = Crowd(EntityKind.Banshee, 40);
        Assert.NotEqual(SpawnRoll.Choose(placed, 50, Difficulty.Medium, 1), SpawnRoll.Choose(placed, 50, Difficulty.Medium, 2));
    }

    // Breaks if the chance is turned round, or is not the one given. 1000 monsters: the share is within 5 of the chance.
    [Theory]
    [InlineData(60)]
    [InlineData(80)]
    public void About_the_given_share_turns_up(int percent)
    {
        int present = SpawnRoll.Choose(Crowd(EntityKind.Banshee, 1000), percent, Difficulty.Medium, 3).Count;
        Assert.InRange(present, percent * 10 - 50, percent * 10 + 50);
    }

    // Breaks if a harder difficulty can take away a monster an easier one had, on the same seed.
    [Fact]
    public void A_higher_chance_keeps_every_monster_of_a_lower_one()
    {
        var placed = Crowd(EntityKind.Banshee, 30);
        Assert.All(Seeds, seed => Assert.Subset(SpawnRoll.Choose(placed, 80, Difficulty.Medium, seed).ToHashSet(), SpawnRoll.Choose(placed, 60, Difficulty.Medium, seed).ToHashSet()));
    }

    // Breaks if a monster is there on a difficulty the map does not allow it on, even one marked always.
    [Theory]
    [InlineData(Difficulty.Easy, false)]
    [InlineData(Difficulty.Medium, false)]
    [InlineData(Difficulty.Hard, true)]
    public void A_monster_is_there_only_on_a_difficulty_it_is_allowed_on(Difficulty difficulty, bool there)
    {
        var limited = new EnemyPlacement(EntityKind.Banshee, new Vec3(0, 0, 0), Always: true, AllowedDifficulties: DifficultySet.Hard);

        Assert.Equal(there, SpawnRoll.Choose([limited], All, difficulty, 1).Contains(limited));
    }

    // Breaks if a monster left out by its difficulties draws a roll and so moves the rolls of those after it.
    [Fact]
    public void A_monster_left_out_by_difficulty_does_not_change_the_rolls_of_the_others()
    {
        var placed = Crowd(EntityKind.Banshee, 40);
        EnemyPlacement[] limited = [placed[0] with { AllowedDifficulties = DifficultySet.Hard }, .. placed];

        Assert.All(Seeds, seed => Assert.Equal(SpawnRoll.Choose(placed, 50, Difficulty.Medium, seed), SpawnRoll.Choose(limited, 50, Difficulty.Medium, seed)));
    }

    // Breaks if a monster left out by its difficulties stops the only other one of its kind from being one of a kind.
    [Fact]
    public void A_monster_left_out_by_difficulty_does_not_count_for_one_of_a_kind()
    {
        var alone = new EnemyPlacement(EntityKind.HollowWarden, new Vec3(0, 0, 0));
        var limited = alone with { Pos = new Vec3(1, 0, 0), AllowedDifficulties = DifficultySet.Hard };

        Assert.All(Seeds, seed => Assert.Equal([alone], SpawnRoll.Choose([alone, limited], None, Difficulty.Easy, seed)));
    }
}
