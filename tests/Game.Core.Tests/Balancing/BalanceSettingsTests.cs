using System.Linq;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;
using static Game.Core.Tests.Balancing.BalanceText;

namespace Game.Core.Tests.Balancing;

public class BalanceSettingsTests
{
    static readonly BalanceKey Number = BalanceKeys.HeroSpeed;
    static readonly BalanceKey Whole = BalanceKeys.HeroHp;
    static readonly BalanceKey FromZero = BalanceKeys.SwordDamageMin;

    static string WrongProperty(string text) => Assert.Throws<BalanceFormatException>(() => BalanceSettings.Parse(text)).Property;

    // Breaks if a value is filed under another name, or a fraction is lost.
    [Fact]
    public void A_setting_is_read_by_its_name()
    {
        var settings = BalanceSettings.Parse(With((Number, 2.5f), (Whole, 17f)));
        Assert.Equal((2.5f, 17), (settings.Number(Number), settings.Whole(Whole)));
    }

    // Breaks if a comment, a blank line or a Windows line end is read as part of a setting.
    [Fact]
    public void Comments_blank_lines_and_carriage_returns_are_ignored()
    {
        var decorated = "# a heading\r\n\r\n" + With((Whole, 9f)).Replace("\n", "   # why\r\n");
        Assert.Equal(9, BalanceSettings.Parse(decorated).Whole(Whole));
    }

    // Breaks if a misspelt setting is skipped and the file still loads.
    [Fact]
    public void An_unknown_setting_is_named() =>
        Assert.Equal("hero.sped", WrongProperty(With() + "\n" + Line("hero.sped", Neutral)));

    // Breaks if a setting left out is quietly given a value from the code.
    [Fact]
    public void A_missing_setting_is_named() => Assert.Equal(Number.Name, WrongProperty(WithText((Number, null))));

    // Breaks if one of two values silently wins.
    [Fact]
    public void A_setting_given_twice_is_named() => Assert.Equal(Number.Name, WrongProperty(With() + "\n" + Line(Number.Name, Neutral)));

    [Fact]
    public void A_line_without_a_value_is_named_by_its_number() => Assert.Equal("line 1", WrongProperty("hero.speed\n" + With()));

    [Theory]
    [InlineData("")]
    [InlineData("fast")]
    [InlineData("2,5")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void Text_that_is_not_a_finite_number_is_named(string value) => Assert.Equal(Number.Name, WrongProperty(WithText((Number, value))));

    // Breaks if something divided by, or a range, may be zero or less.
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void A_number_that_must_be_positive_is_named(string value) => Assert.Equal(Number.Name, WrongProperty(WithText((Number, value))));

    [Theory]
    [InlineData("0")]
    [InlineData("1.5")]
    public void A_count_that_is_not_a_positive_whole_number_is_named(string value) => Assert.Equal(Whole.Name, WrongProperty(WithText((Whole, value))));

    [Fact]
    public void A_count_that_may_be_zero_is_accepted_at_zero() => Assert.Equal(0, BalanceSettings.Parse(WithText((FromZero, "0"))).Whole(FromZero));

    [Fact]
    public void A_count_that_may_be_zero_is_named_when_negative() => Assert.Equal(FromZero.Name, WrongProperty(WithText((FromZero, "-1"))));

    static string AskingFor(string? difficulty) =>
        With().Replace(DifficultyLine, difficulty == null ? "" : Line(BalanceKeys.DefaultDifficulty, difficulty));

    // Breaks if the file's choice of difficulty is not read.
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    public void The_difficulty_asked_for_is_read_by_its_name(Difficulty difficulty) =>
        Assert.Equal(difficulty, BalanceSettings.Parse(AskingFor(difficulty.Name())).DefaultDifficulty);

    [Theory]
    [InlineData("nightmare")]
    [InlineData("1")]
    [InlineData("")]
    public void A_word_that_is_no_difficulty_is_named_with_the_word(string word)
    {
        var error = Assert.Throws<BalanceFormatException>(() => BalanceSettings.Parse(AskingFor(word)));
        Assert.Equal(BalanceKeys.DefaultDifficulty, error.Property);
        Assert.Contains($"'{word}'", error.Message);
    }

    [Fact]
    public void A_file_that_asks_for_no_difficulty_is_rejected() => Assert.Equal(BalanceKeys.DefaultDifficulty, WrongProperty(AskingFor(null)));

    [Fact]
    public void A_difficulty_given_twice_is_named() => Assert.Equal(BalanceKeys.DefaultDifficulty, WrongProperty(With() + "\n" + DifficultyLine));

    [Theory]
    [InlineData("101")]
    [InlineData("-1")]
    [InlineData("50.5")]
    public void A_share_that_is_not_a_whole_percent_is_named(string value)
    {
        var key = BalanceKeys.SpawnPercent(Difficulty.Easy);
        Assert.Equal(key.Name, WrongProperty(WithText((key, value))));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("100")]
    public void Either_end_of_the_percent_range_is_accepted(string value)
    {
        var key = BalanceKeys.SpawnPercent(Difficulty.Easy);
        Assert.Equal(int.Parse(value), BalanceSettings.Parse(WithText((key, value))).Whole(key));
    }

    // Breaks if picking another difficulty in the file looks like a change of the numbers.
    [Fact]
    public void The_difficulty_asked_for_does_not_change_the_hash() =>
        Assert.Equal(BalanceSettings.Parse(With()).Hash(), BalanceSettings.Parse(AskingFor(Difficulty.Hard.Name())).Hash());

    // Breaks if a result cannot be told from one played with other numbers.
    [Fact]
    public void Another_value_gives_another_hash() =>
        Assert.NotEqual(BalanceSettings.Parse(With()).Hash(), BalanceSettings.Parse(With((Number, 2f))).Hash());

    // Breaks if editing a comment or moving a line looks like a change of balance.
    [Fact]
    public void Comments_and_line_order_do_not_change_the_hash()
    {
        var reordered = "# edited\n" + Lines(With().Split('\n').Reverse());
        Assert.Equal(BalanceSettings.Parse(With()).Hash(), BalanceSettings.Parse(reordered).Hash());
    }

    // Breaks if the refusal of a wrong difficulty word lists the difficulties otherwise than it always has.
    [Fact]
    public void The_difficulty_choices_read_as_before() => Assert.Equal("easy, medium or hard", Difficulties.Choices);

    // Breaks if an element word is kept as a number again, or read as another element.
    [Fact]
    public void An_element_setting_is_read_as_its_element()
    {
        var key = BalanceKeys.ElementOf(AnyCreature);
        Assert.Equal(Element.Water, BalanceSettings.Parse(WithText((key, Element.Water.Name()))).ElementOf(key));
    }

    // Breaks if a word that is no element is taken as one, or the refusal no longer says which setting and word.
    [Fact]
    public void A_word_that_is_no_element_is_named_with_the_word()
    {
        const string Word = "stone";
        var key = BalanceKeys.ElementOf(AnyCreature);
        var error = Assert.Throws<BalanceFormatException>(() => BalanceSettings.Parse(WithText((key, Word))));
        Assert.Equal(key.Name, error.Property);
        Assert.Contains(Word, error.Message);
    }

    // Breaks if elements drop out of the fingerprint: two files that play differently would look alike in results.
    [Fact]
    public void Another_element_is_another_fingerprint()
    {
        var key = BalanceKeys.ElementOf(AnyCreature);
        Assert.NotEqual(BalanceSettings.Parse(WithText((key, Element.Air.Name()))).Hash(), BalanceSettings.Parse(WithText((key, Element.Water.Name()))).Hash());
    }

    static string AnyCreature => TypeTables.Entity(EntityKind.Banshee).Name;
}
