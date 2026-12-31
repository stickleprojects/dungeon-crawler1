using System;
using Xunit;

namespace Game.Bots.Tests;

public class BotSettingsTests
{
    // Breaks if a kind gets another kind's numbers: the plan's table is the source.
    [Theory]
    [InlineData(BotKind.Beginner, 20, 30)]
    [InlineData(BotKind.Regular, 10, 65)]
    [InlineData(BotKind.Expert, 5, 95)]
    public void Each_kind_reacts_and_dodges_as_the_plan_says(BotKind kind, int reaction, int dodge)
    {
        var settings = BotSettings.For(kind);

        Assert.Equal(reaction, settings.ReactionTicks);
        Assert.Equal(dodge, settings.DodgePercent);
    }

    // Breaks if a kind gets another's accuracy, or the Expert is made to miss (ADR: the bots' accuracy).
    [Theory]
    [InlineData(BotKind.Beginner, 70)]
    [InlineData(BotKind.Regular, 85)]
    [InlineData(BotKind.Expert, 100)]
    public void Each_kind_has_its_fireball_accuracy(BotKind kind, int percent) =>
        Assert.Equal(percent, BotSettings.For(kind).FireballAccuracyPercent);

    // Breaks if a chance outside 0 to 100 is taken.
    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void An_accuracy_outside_nought_to_a_hundred_is_refused_by_name(int percent)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => BotSettings.For(BotKind.Regular) with { FireballAccuracyPercent = percent });

        Assert.Equal(nameof(BotSettings.FireballAccuracyPercent), error.ParamName);
    }

    // Breaks if a one-weapon bot stops being the Regular bot with one weapon, so that it would measure skill and not the weapon.
    [Theory]
    [InlineData(BotKind.SwordOnly, BotWeapons.SwordOnly)]
    [InlineData(BotKind.FireballOnly, BotWeapons.FireballOnly)]
    public void A_one_weapon_bot_is_the_regular_bot_with_one_weapon(BotKind kind, BotWeapons weapons)
    {
        Assert.Equal(BotSettings.For(BotKind.Regular) with { Weapons = weapons }, BotSettings.For(kind));
    }

    // Breaks if Regular starts using the Expert's knowledge, or the Expert loses it.
    [Theory]
    [InlineData(BotKind.Beginner, false)]
    [InlineData(BotKind.Regular, false)]
    [InlineData(BotKind.Expert, true)]
    public void Only_the_expert_knows_the_tricks(BotKind kind, bool knows)
    {
        var settings = BotSettings.For(kind);

        Assert.Equal((knows, knows, knows), (settings.ThrowsFromSpots, settings.UsesCover, settings.LeadsCrowds));
    }

    // Breaks if "seldom swaps" is lost: it is the Beginner's weakness with weapons.
    [Fact]
    public void The_beginner_seldom_swaps() =>
        Assert.True(BotSettings.For(BotKind.Beginner).SwapWaitTicks > BotSettings.For(BotKind.Regular).SwapWaitTicks);

    // Breaks if the Beginner stops collecting every potion and hunting every monster, or the others start to (Kieron, 28 Dec).
    [Theory]
    [InlineData(BotKind.Beginner, 100, true)]
    [InlineData(BotKind.Regular, 50, false)]
    [InlineData(BotKind.Expert, 50, false)]
    public void Only_the_beginner_collects_whenever_hurt_and_hunts_all_it_sees(BotKind kind, int below, bool hunts)
    {
        var settings = BotSettings.For(kind);

        Assert.Equal((below, hunts), (settings.FetchesPotionsBelowPercent, settings.HuntsAllItSees));
    }

    // Each breaks if a bad value is taken and the game played with it; the error must name the value.
    [Theory]
    [InlineData(nameof(BotSettings.ReactionTicks))]
    [InlineData(nameof(BotSettings.DodgePercent))]
    [InlineData(nameof(BotSettings.SwapWaitTicks))]
    public void A_negative_value_is_refused_by_name(string property)
    {
        var good = BotSettings.For(BotKind.Regular);

        var error = Assert.Throws<ArgumentOutOfRangeException>(() => property switch
        {
            nameof(BotSettings.ReactionTicks) => good with { ReactionTicks = -1 },
            nameof(BotSettings.DodgePercent) => good with { DodgePercent = -1 },
            _ => good with { SwapWaitTicks = -1 },
        });

        Assert.Equal(property, error.ParamName);
    }

    [Fact]
    public void A_dodge_chance_over_a_hundred_is_refused_by_name()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => BotSettings.For(BotKind.Regular) with { DodgePercent = 101 });

        Assert.Equal(nameof(BotSettings.DodgePercent), error.ParamName);
    }

    // Breaks if a share of health outside 0 to 100 is taken: below 0 means nothing, above 100 fetches what cannot be drunk.
    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void A_potion_share_outside_nought_to_a_hundred_is_refused_by_name(int percent)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => BotSettings.For(BotKind.Regular) with { FetchesPotionsBelowPercent = percent });

        Assert.Equal(nameof(BotSettings.FetchesPotionsBelowPercent), error.ParamName);
    }

    [Fact]
    public void A_weapon_choice_that_does_not_exist_is_refused_by_name()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => BotSettings.For(BotKind.Regular) with { Weapons = (BotWeapons)99 });

        Assert.Equal(nameof(BotSettings.Weapons), error.ParamName);
    }

    [Fact]
    public void A_kind_that_does_not_exist_is_refused_by_name()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => BotSettings.For((BotKind)99));

        Assert.Equal("kind", error.ParamName);
    }
}
