using System;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;
using static Game.Core.Tests.Balancing.BalanceText;

namespace Game.Core.Tests.Balancing;

public class BalanceTests
{
    static readonly EnemyKeys Banshee = BalanceKeys.Enemy(MapObjectTypeOf(EntityKind.Banshee));
    static readonly EnemyKeys Warden = BalanceKeys.Enemy(MapObjectTypeOf(EntityKind.HollowWarden));
    static readonly EnemyKeys Shade = BalanceKeys.Enemy(MapObjectTypeOf(EntityKind.CinderShade));
    static readonly EnemyKeys Coffer = BalanceKeys.Enemy(MapObjectTypeOf(EntityKind.GnashingCoffer));

    static readonly EnemyKeys Crawler = BalanceKeys.Enemy(MapObjectTypeOf(EntityKind.SlagCrawler));

    static string MapObjectTypeOf(EntityKind kind) => TypeTables.Entity(kind).Name;

    static string WrongProperty(string text) => Assert.Throws<BalanceFormatException>(() => Balance.Parse(text)).Property;

    static Balance Of(params (BalanceKey Key, float Value)[] given) => Balance.Parse(With(given));

    [Fact]
    public void The_hero_gets_his_numbers() =>
        Assert.Equal(new HeroBalance(11, 2.5f, 3.5f), Of((BalanceKeys.HeroHp, 11), (BalanceKeys.HeroSpeed, 2.5f), (BalanceKeys.HeroChestRange, 3.5f)).Hero);

    // The one place the file's least and most become Core's least and spread.
    [Fact]
    public void The_sword_gets_its_numbers_and_the_spread_counts_both_ends() =>
        Assert.Equal(new SwordBalance(1.5f, 3, 5, 12),
            Of((BalanceKeys.SwordRange, 1.5f), (BalanceKeys.SwordDamageMin, 3), (BalanceKeys.SwordDamageMax, 7), (BalanceKeys.SwordCooldown, 12)).Sword);

    // Breaks if one of the fire staff's settings is not read, or two are swapped.
    [Fact]
    public void The_fireball_gets_its_numbers() =>
        Assert.Equal(new FireballBalance(8f, 7f, 2f, 4, 3, 30, 12, 2, 4),
            Of((BalanceKeys.FireballRange, 8), (BalanceKeys.FireballSpeed, 7), (BalanceKeys.FireballSplash, 2), (BalanceKeys.FireballDamageMin, 4),
                (BalanceKeys.FireballDamageMax, 6), (BalanceKeys.FireballCooldown, 30), (BalanceKeys.FireballWindUp, 12),
                (BalanceKeys.FireballInstantDamageMin, 2), (BalanceKeys.FireballInstantDamageMax, 5)).Fireball);

    [Fact]
    public void An_instant_cast_most_damage_below_its_least_is_named() =>
        Assert.Equal(BalanceKeys.FireballInstantDamageMax.Name,
            WrongProperty(With((BalanceKeys.FireballInstantDamageMin, 3f), (BalanceKeys.FireballInstantDamageMax, 2f))));

    // Breaks if a difficulty's enemy factor is applied to the hero's ball.
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Hard)]
    public void The_hero_does_the_same_damage_with_either_cast_at_every_difficulty(Difficulty difficulty) =>
        Assert.Equal(Balance.Parse(TestBalance.Text, Difficulty.Medium).Fireball, Balance.Parse(TestBalance.Text, difficulty).Fireball);

    // Breaks if a wind-up longer than the wait is accepted: the next cast could begin while this one is still in the hand.
    [Fact]
    public void A_fireball_wind_up_longer_than_its_wait_is_named() =>
        Assert.Equal(BalanceKeys.FireballWindUp.Name, WrongProperty(With((BalanceKeys.FireballCooldown, 10f), (BalanceKeys.FireballWindUp, 11f))));

    // Breaks if the check also refuses a wind-up exactly as long as the wait.
    [Fact]
    public void A_fireball_wind_up_as_long_as_its_wait_is_accepted() =>
        Assert.Equal(10, Of((BalanceKeys.FireballCooldown, 10), (BalanceKeys.FireballWindUp, 10)).Fireball.WindUpTicks);

    // Breaks if no wind-up is accepted: the countdown would start at none and the ball would never leave.
    [Fact]
    public void A_fireball_wind_up_of_no_length_is_named() =>
        Assert.Equal(BalanceKeys.FireballWindUp.Name, WrongProperty(With((BalanceKeys.FireballWindUp, 0f))));

    // Breaks if the potion's heal is not read from its setting.
    [Fact]
    public void A_healing_potion_gets_how_much_it_heals() =>
        Assert.Equal(new HealingPotionBalance(7), Of((BalanceKeys.HealingPotionHeal, 7)).HealingPotion);

    // Breaks if a potion that heals nothing is accepted: it would vanish for no gain.
    [Fact]
    public void A_potion_that_heals_nothing_is_named() =>
        Assert.Equal(BalanceKeys.HealingPotionHeal.Name, WrongProperty(With((BalanceKeys.HealingPotionHeal, 0f))));

    // Breaks if the two corpse times are swapped or not read: bodies go at once, or never.
    [Fact]
    public void A_corpse_gets_how_long_it_lies_and_how_long_it_fades() =>
        Assert.Equal(new CorpseBalance(40, 8), Of((BalanceKeys.CorpseLinger, 40), (BalanceKeys.CorpseFade, 8)).Corpse);

    // Breaks if a fade of no length is accepted: the share gone is then divided by zero.
    [Fact]
    public void A_fade_of_no_length_is_named() =>
        Assert.Equal(BalanceKeys.CorpseFade.Name, WrongProperty(With((BalanceKeys.CorpseFade, 0f))));

    [Fact]
    public void An_enemy_gets_its_numbers_and_the_shape_of_its_type()
    {
        var balance = Of((Banshee.Hp, 13), (Banshee.Speed, 2f), (Banshee.AggroRange, 5f), (Banshee.AttackRange, 2f), (Banshee.LeashFactor, 1.5f),
            (Banshee.DamageMin, 2), (Banshee.DamageMax, 4), (Banshee.AttackCooldown, 20), (Banshee.Spacing, 0.5f));
        var shape = TypeTables.ShapeOf(EntityKind.Banshee);
        var expected = new EnemyType(shape.Behaviour, 2f, shape.FloatHeight, shape.AimHeight, 5f, 2f, 3f, 2, 3, 20, 0.5f, shape.WallClearance)
        {
            Solid = shape.Solid,
            WakesWhenHurt = shape.WakesWhenHurt,
        };
        Assert.Equal(expected, balance.EnemyOf(EntityKind.Banshee));
        Assert.Equal(13, balance.MaxHpOf(EntityKind.Banshee));
    }

    // Breaks if a kind with no name is given hit points, or refused without saying which.
    [Fact]
    public void A_kind_with_no_name_has_no_hit_points_and_is_named()
    {
        var unknown = (EntityKind)int.MaxValue;
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => TestBalance.Shipped.MaxHpOf(unknown));
        Assert.Equal(unknown, error.ActualValue);
    }

    [Fact]
    public void A_wind_up_enemy_gets_its_warning_and_its_strike_angle()
    {
        var warden = Of((Warden.AttackCooldown, 30), (Warden.WindUp, 10), (Warden.StrikeHalfAngle, 0.5f)).EnemyOf(EntityKind.HollowWarden);
        Assert.Equal((10, 0.5f), (warden.WindUpTicks, warden.StrikeHalfAngle));
    }

    [Fact]
    public void A_thrower_gets_its_ball()
    {
        var shade = Of((Shade.AttackRange, 9), (Shade.KeepFar, 8), (Shade.KeepNear, 3), (Shade.BallSpeed, 5), (Shade.BallSplash, 0.5f)).EnemyOf(EntityKind.CinderShade);
        Assert.Equal(new ThrownBall(TypeTables.ShapeOf(EntityKind.CinderShade).LaunchHeight, 5f, 0.5f, 3f, 8f), shade.Ball);
    }

    [Fact]
    public void An_ambusher_gets_its_hop()
    {
        var coffer = Of((Coffer.HopTicks, 7), (Coffer.RestTicks, 2), (Coffer.WakeTicks, 11)).EnemyOf(EntityKind.GnashingCoffer);
        Assert.Equal(new HopGait(7, 2, TypeTables.ShapeOf(EntityKind.GnashingCoffer).HopHeight, 11), coffer.Hop);
    }

    [Fact]
    public void A_home_dweller_gets_its_home()
    {
        var crawler = Of((Crawler.HomeSpeed, 3.5f), (Crawler.RetreatPercent, 40), (Crawler.HealInterval, 7)).EnemyOf(EntityKind.SlagCrawler);
        Assert.Equal(new HomeGround(TypeTables.ShapeOf(EntityKind.SlagCrawler).HomeTerrain, 3.5f, 40, 7), crawler.Home);
    }

    [Fact]
    public void Asking_for_the_enemy_numbers_of_the_hero_throws_and_names_the_kind()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => Of().EnemyOf(EntityKind.Hero));
        Assert.Equal(EntityKind.Hero, error.ActualValue);
    }

    // Breaks if a new enemy type, or one of its settings, is not asked of the file.
    [Fact]
    public void Every_enemy_type_has_settings_the_file_must_give()
    {
        var owners = BalanceKeys.All.Select(key => key.Name.Split('.')[0]).ToHashSet();
        Assert.All(TypeTables.AllEnemies, enemy => Assert.Contains(enemy.Name, owners));
    }

    [Fact]
    public void A_most_damage_below_the_least_is_named() =>
        Assert.Equal(BalanceKeys.SwordDamageMax.Name, WrongProperty(With((BalanceKeys.SwordDamageMin, 3f), (BalanceKeys.SwordDamageMax, 2f))));

    [Fact]
    public void A_wind_up_longer_than_the_cooldown_is_named() =>
        Assert.Equal(Warden.WindUp.Name, WrongProperty(With((Warden.WindUp, 2f))));

    [Fact]
    public void A_leash_shorter_than_the_attack_range_is_named() =>
        Assert.Equal(Banshee.LeashFactor.Name, WrongProperty(With((Banshee.LeashFactor, 0.5f))));

    [Fact]
    public void A_strike_angle_past_all_round_is_named() =>
        Assert.Equal(Warden.StrikeHalfAngle.Name, WrongProperty(With((Warden.StrikeHalfAngle, 4f))));

    [Fact]
    public void A_thrower_that_keeps_nearer_far_than_near_is_named() =>
        Assert.Equal(Shade.KeepNear.Name, WrongProperty(With((Shade.KeepNear, 2f), (Shade.AttackRange, 3f))));

    [Fact]
    public void A_thrower_that_stops_out_of_reach_of_its_throw_is_named() =>
        Assert.Equal(Shade.KeepFar.Name, WrongProperty(With((Shade.KeepFar, 2f))));
}
