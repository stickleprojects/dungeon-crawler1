using System;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;
using static Game.Core.Tests.Balancing.BalanceText;

namespace Game.Core.Tests.Balancing;

/// <summary>What a difficulty does to the numbers of a balance file.</summary>
public class DifficultyTests
{
    static readonly EnemyKeys Banshee = BalanceKeys.Enemy(TypeTables.Entity(EntityKind.Banshee).Name);
    static readonly FactorKeys Easy = BalanceKeys.Factors(Difficulty.Easy);
    static readonly FactorKeys Hard = BalanceKeys.Factors(Difficulty.Hard);

    // A baseline and factors whose products are all different, and none a half.
    static readonly string Text = With((Banshee.Hp, 20), (Banshee.Speed, 2), (Banshee.DamageMin, 4), (Banshee.DamageMax, 8),
        (Easy.Hp, 0.5f), (Easy.Damage, 0.75f), (Easy.Speed, 0.25f), (Hard.Hp, 1.5f), (Hard.Damage, 2), (Hard.Speed, 3),
        (BalanceKeys.SpawnPercent(Difficulty.Easy), 10), (BalanceKeys.SpawnPercent(Difficulty.Medium), 20), (BalanceKeys.SpawnPercent(Difficulty.Hard), 30));

    static (int Hp, float Speed, int DamageMin, int DamageSpread) BansheeAt(Difficulty difficulty)
    {
        var balance = Balance.Parse(Text, difficulty);
        var banshee = balance.EnemyOf(EntityKind.Banshee);
        return (balance.MaxHpOf(EntityKind.Banshee), banshee.Speed, banshee.DamageMin, banshee.DamageSpread);
    }

    // Breaks if medium, the baseline, moves a number.
    [Fact]
    public void Medium_plays_the_numbers_as_written() => Assert.Equal((20, 2f, 4, 5), BansheeAt(Difficulty.Medium));

    // Breaks if a factor lands on the wrong stat, or another difficulty's factors are used.
    [Fact]
    public void Easy_multiplies_enemy_hit_points_speed_and_damage_by_its_factors() => Assert.Equal((10, 0.5f, 3, 4), BansheeAt(Difficulty.Easy));

    [Fact]
    public void Hard_multiplies_enemy_hit_points_speed_and_damage_by_its_factors() => Assert.Equal((30, 6f, 8, 9), BansheeAt(Difficulty.Hard));

    // Breaks if a factor reaches a timing, the shade's ball, the fireball's range or a corpse: the factors are for hit points, damage
    // and speed only, so a warning is as long and a shot as fast on hard as on medium. Played on the game's own file.
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Hard)]
    public void Warnings_shots_ranges_and_corpses_are_the_same_at_every_difficulty(Difficulty difficulty)
    {
        var medium = Balance.Parse(TestBalance.Text, Difficulty.Medium);
        var other = Balance.Parse(TestBalance.Text, difficulty);

        Assert.Equal(medium.EnemyOf(EntityKind.HollowWarden).WindUpTicks, other.EnemyOf(EntityKind.HollowWarden).WindUpTicks);
        Assert.Equal(medium.EnemyOf(EntityKind.CinderShade).Ball, other.EnemyOf(EntityKind.CinderShade).Ball);
        Assert.Equal(medium.Fireball, other.Fireball);
        Assert.Equal(medium.Corpse, other.Corpse);
    }

    // Breaks if a retune of the shade, the easy factor or the fireball lets one ball kill it, or makes it need a third (Kieron wants two).
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    public void The_shipped_shade_takes_exactly_two_fireballs(Difficulty difficulty)
    {
        var balance = Balance.Parse(TestBalance.Text, difficulty);
        var fireball = balance.Fireball;
        int most = fireball.DamageMin + fireball.DamageSpread - 1;

        Assert.InRange(balance.MaxHpOf(EntityKind.CinderShade), most + 1, 2 * fireball.DamageMin);
    }

    // Breaks if a retune lets the coffer outrun the hero, so that he can no longer get away from it.
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    public void The_shipped_coffer_is_slower_than_the_hero(Difficulty difficulty)
    {
        var balance = Balance.Parse(TestBalance.Text, difficulty);
        var coffer = balance.EnemyOf(EntityKind.GnashingCoffer);
        var hop = coffer.Hop!;

        // It moves only while in the air, so its pace over a whole hop and rest is what the hero has to beat.
        Assert.True(coffer.Speed * hop.AirTicks / (hop.AirTicks + hop.RestTicks) < balance.Hero.Speed);
    }

    // Breaks if the difficulty's speed factor misses the second speed an enemy has.
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Hard)]
    public void The_speed_factor_reaches_the_speed_at_home(Difficulty difficulty)
    {
        var medium = Balance.Parse(TestBalance.Text, Difficulty.Medium).EnemyOf(EntityKind.SlagCrawler);
        var other = Balance.Parse(TestBalance.Text, difficulty).EnemyOf(EntityKind.SlagCrawler);

        Assert.Equal(other.Speed / medium.Speed, other.Home!.Speed / medium.Home!.Speed, 3);
        Assert.NotEqual(medium.Home.Speed, other.Home.Speed);
    }

    [Theory]
    [InlineData(Difficulty.Easy, 10)]
    [InlineData(Difficulty.Medium, 20)]
    [InlineData(Difficulty.Hard, 30)]
    public void Each_difficulty_has_its_own_spawn_chance(Difficulty difficulty, int percent) =>
        Assert.Equal(percent, Balance.Parse(Text, difficulty).SpawnPercent);

    // Breaks if a difficulty reaches the hero or his weapons.
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Hard)]
    public void The_hero_and_his_weapons_are_the_same_at_every_difficulty(Difficulty difficulty)
    {
        var medium = Balance.Parse(Text, Difficulty.Medium);
        var other = Balance.Parse(Text, difficulty);
        Assert.Equal((medium.Hero, medium.Sword, medium.Fireball), (other.Hero, other.Sword, other.Fireball));
    }

    [Fact]
    public void A_half_is_rounded_up()
    {
        var balance = Balance.Parse(With((Banshee.Hp, 5), (Banshee.DamageMin, 2), (Banshee.DamageMax, 5), (Easy.Hp, 0.5f), (Easy.Damage, 0.75f)), Difficulty.Easy);
        var banshee = balance.EnemyOf(EntityKind.Banshee);
        Assert.Equal((3, 2, 3), (balance.MaxHpOf(EntityKind.Banshee), banshee.DamageMin, banshee.DamageSpread));
    }

    // Breaks if a small factor leaves an enemy that is dead from the start.
    [Fact]
    public void An_enemy_keeps_at_least_one_hit_point() =>
        Assert.Equal(1, Balance.Parse(With((Easy.Hp, 0.1f)), Difficulty.Easy).MaxHpOf(EntityKind.Banshee));

    [Fact]
    public void With_no_difficulty_asked_for_the_files_is_played()
    {
        var text = Text.Replace(DifficultyLine, Line(BalanceKeys.DefaultDifficulty, Difficulty.Hard.Name()));
        Assert.Equal(Difficulty.Hard, Balance.Parse(text).Difficulty);
    }

    [Fact]
    public void A_difficulty_asked_for_wins_over_the_files() => Assert.Equal(Difficulty.Easy, Balance.Parse(Text, Difficulty.Easy).Difficulty);

    [Fact]
    public void Medium_has_no_factors_of_its_own() => Assert.Throws<ArgumentOutOfRangeException>(() => BalanceKeys.Factors(Difficulty.Medium));

    // Breaks if the file's words and the names in results drift apart.
    [Theory]
    [InlineData("easy", Difficulty.Easy)]
    [InlineData("medium", Difficulty.Medium)]
    [InlineData("hard", Difficulty.Hard)]
    public void A_difficulty_and_its_word_map_both_ways(string word, Difficulty difficulty)
    {
        Assert.True(Difficulties.TryParse(word, out var parsed));
        Assert.Equal((difficulty, word), (parsed, difficulty.Name()));
    }
}
