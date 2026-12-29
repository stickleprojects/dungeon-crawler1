using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Client;
using Game.Core.Balancing;
using Game.Core.Tests.Support;
using Xunit;

namespace BalanceCheck.Tests;

public class BalanceChangeLimitsTests
{
    static string ShippedLimitsText()
    {
        using var stream = typeof(BalanceChangeLimitsTests).Assembly.GetManifestResourceStream("tool/limits.cfg")!;
        return new StreamReader(stream).ReadToEnd();
    }

    /// <summary>The shipped balance with settings given other values, as "name value" pairs.</summary>
    static string Proposed(string changes) => changes.Split(';').Aggregate(TestBalance.Text, (text, change) =>
    {
        var words = change.Split(' ');
        var line = new Regex($@"^{Regex.Escape(words[0])}(\s*=\s*)\S+", RegexOptions.Multiline);
        Assert.Matches(line, text);
        return line.Replace(text, $"{words[0]}${{1}}{words[1]}");
    });

    // Breaks if a change within every limit is refused.
    [Fact]
    public void A_change_within_the_limits_is_allowed() =>
        BalanceChangeLimits.Parse(ShippedLimitsText()).ThrowIfBreaksLimit(TestBalance.Text,
            Proposed("hero.hp 33;sword.cooldown_ticks 11;healing_potion.heal 11"));

    // Breaks if a limit of the plan is not applied, or the refusal does not name the setting.
    [Theory]
    [InlineData("hollow_warden.hp 35", "hollow_warden.hp")]                 // locked
    [InlineData("hero.hp 44", "hero.hp")]                                   // more than 20%
    [InlineData("gnashing_coffer.wind_up_ticks 8", "gnashing_coffer.wind_up_ticks")] // outside its range
    [InlineData("gnashing_coffer.speed 4.2;hero.speed 4", "gnashing_coffer.speed")] // hard would let it keep up
    [InlineData("cinder_shade.hp 13", "cinder_shade.hp")]                   // a third fireball
    [InlineData("difficulty hard", "difficulty")]
    public void A_change_beyond_a_limit_is_refused_by_name(string changes, string setting) =>
        Assert.Equal(setting, Assert.Throws<InputFormatException>(() =>
            BalanceChangeLimits.Parse(ShippedLimitsText()).ThrowIfBreaksLimit(TestBalance.Text, Proposed(changes))).Property);

    // Breaks if more settings than the plan allows may move in one proposal.
    [Fact]
    public void A_fourth_changed_setting_is_refused()
    {
        var limits = BalanceChangeLimits.Parse(ShippedLimitsText());
        string proposed = Proposed("hero.hp 33;sword.cooldown_ticks 11;healing_potion.heal 11;banshee.hp 13");

        var error = Assert.Throws<InputFormatException>(() => limits.ThrowIfBreaksLimit(TestBalance.Text, proposed));

        Assert.Contains("at most 3", error.Message);
    }

    // Breaks if a warning can be shortened below the floor where its range would let it.
    [Fact]
    public void A_warning_is_never_shorter_than_the_floor()
    {
        var limits = BalanceChangeLimits.Parse("max_changed_settings 3\nmax_change_percent 20\nmin_wind_up_ticks 10");

        var error = Assert.Throws<InputFormatException>(() => limits.ThrowIfBreaksLimit(TestBalance.Text, TestBalance.Text));

        Assert.Equal("gnashing_coffer.wind_up_ticks", error.Property);
    }

    // Breaks if the report cannot say what a proposal changed.
    [Fact]
    public void Changed_settings_are_listed() =>
        Assert.Equal(["difficulty: medium -> hard", $"hero.hp: {TestBalance.Shipped.Hero.Hp} -> 33"],
            BalanceChangeLimits.ListChangedSettings(BalanceSettings.Parse(TestBalance.Text), BalanceSettings.Parse(Proposed("difficulty hard;hero.hp 33"))).Order());

    // Breaks if a bad limits file is accepted, or the error does not say what is wrong.
    [Theory]
    [InlineData("range hero.hpp 1 2", "hero.hpp")]
    [InlineData("range hero.hp 2 1", "hero.hp")]
    [InlineData("range hero.hp 1 2\nrange hero.hp 1 2", "hero.hp")]
    [InlineData("range hero.hp 1", "line 1.range")]
    [InlineData("max_changed_settings -1", "max_changed_settings")]
    [InlineData("max_changed_settings 1\nmax_changed_settings 1", "max_changed_settings")]
    [InlineData("slower_than_hero ogre", "line 1.slower_than_hero")]
    [InlineData("lock hero.hp", "line 1.word")]
    [InlineData("range hero.hp 1 2", "max_changed_settings")]
    public void A_bad_limits_file_is_refused_by_name(string text, string property) =>
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => BalanceChangeLimits.Parse(text)).Property);

    // Breaks if a shipped number is outside its own range, so that the range is wrong or the balance moved past it.
    [Fact]
    public void Every_shipped_value_lies_within_its_range()
    {
        var shipped = BalanceSettings.Parse(TestBalance.Text);

        foreach (var (_, words) in LevelGoals.SplitMeaningfulLines(ShippedLimitsText()).Where(line => line.Value[0] == "range"))
        {
            float value = shipped.Number(BalanceKeys.All.Single(key => key.Name == words[1]));
            Assert.True(value >= float.Parse(words[2], CultureInfo.InvariantCulture) && value <= float.Parse(words[3], CultureInfo.InvariantCulture),
                $"{words[1]} = {value} is outside {words[2]} to {words[3]}");
        }
    }
}
