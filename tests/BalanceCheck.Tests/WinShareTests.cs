using System;
using Game.Bots;
using Game.Core.Balancing;
using Xunit;

namespace BalanceCheck.Tests;

public class WinShareTests
{
    static WinRateTarget Between(float lowest, float highest) => new(BotKind.Regular, Difficulty.Easy, lowest, highest);

    // Breaks if the interval is not Wilson's: 90 wins of 100 is 82.6 to 94.5 percent in the published tables.
    [Fact]
    public void The_range_is_the_Wilson_interval()
    {
        var share = new WinShare(90, 100);

        Assert.Equal(90.0, share.WinPercent);
        Assert.Equal(82.6, share.LowestPercent, 1);
        Assert.Equal(94.5, share.HighestPercent, 1);
    }

    // Breaks if rounding moves a bound off the end, so that "at least 100%" or "at most 0%" could never be told.
    [Theory]
    [InlineData(0, 0.0, false)]
    [InlineData(20, 100.0, true)]
    public void With_every_game_alike_one_bound_is_the_end(int wins, double end, bool upper)
    {
        var share = new WinShare(wins, 20);

        Assert.Equal(end, upper ? share.HighestPercent : share.LowestPercent);
    }

    // Breaks if a verdict ignores the sampling error, or mistakes which side of the wanted range is which.
    [Theory]
    [InlineData(900, 87f, 93f, WinRateVerdict.WithinWanted)]
    [InlineData(500, 87f, 93f, WinRateVerdict.OutsideWanted)]
    [InlineData(990, 0f, 60f, WinRateVerdict.OutsideWanted)]
    [InlineData(870, 87f, 93f, WinRateVerdict.StraddlesWanted)]
    [InlineData(930, 87f, 93f, WinRateVerdict.StraddlesWanted)]
    public void A_verdict_allows_for_the_sampling_error(int wins, float lowest, float highest, WinRateVerdict expected) =>
        Assert.Equal(expected, new WinShare(wins, 1000).VerdictAgainst(Between(lowest, highest)));

    // Breaks if a share of nothing, or more wins than games, is turned into a number.
    [Theory]
    [InlineData(0, 0, "games")]
    [InlineData(2, 1, "wins")]
    [InlineData(-1, 1, "wins")]
    public void Counts_that_cannot_be_are_refused(int wins, int games, string named) =>
        Assert.Equal(named, Assert.Throws<ArgumentOutOfRangeException>(() => new WinShare(wins, games)).ParamName);
}
