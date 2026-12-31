using Game.Bots;
using Game.Client;
using Xunit;

namespace BalanceCheck.Tests;

public class BotOverrideParserTests
{
    // Breaks if a setting is left unchanged, or lands in another one.
    [Fact]
    public void Every_setting_can_be_changed()
    {
        var changed = BotOverrideParser.Parse("reaction_ticks=3,fireball_accuracy_percent=19,dodge_percent=11,swap_wait_ticks=13,potion_percent=17,"
            + "hunts_all_it_sees=true,throws_from_spots=true,uses_cover=true,leads_crowds=true")(BotSettings.For(BotKind.Regular));

        Assert.Equal((3, 11, 13, 17), (changed.ReactionTicks, changed.DodgePercent, changed.SwapWaitTicks, changed.FetchesPotionsBelowPercent));
        Assert.Equal(19, changed.FireballAccuracyPercent);
        Assert.Equal((true, true, true, true), (changed.HuntsAllItSees, changed.ThrowsFromSpots, changed.UsesCover, changed.LeadsCrowds));
        Assert.Equal(BotSettings.For(BotKind.Regular).Weapons, changed.Weapons);
    }

    // Breaks if a bad change is played anyway, or the error does not name what is wrong.
    [Theory]
    [InlineData("courage=1", "courage")]
    [InlineData("reaction_ticks", "reaction_ticks")]
    [InlineData("reaction_ticks=fast", "reaction_ticks")]
    [InlineData("uses_cover=yes", "uses_cover")]
    [InlineData("dodge_percent=101", "dodge_percent")]
    [InlineData("dodge_percent=1,dodge_percent=2", "dodge_percent")]
    public void A_bad_change_is_refused_by_name(string text, string property) =>
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => BotOverrideParser.Parse(text)).Property);
}
