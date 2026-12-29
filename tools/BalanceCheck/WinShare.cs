using System;

namespace BalanceCheck;

/// <summary>Whether a wanted win rate was reached, as far as the number of games can tell.</summary>
public enum WinRateVerdict { WithinWanted, OutsideWanted, StraddlesWanted }

/// <summary>The share of games won, in percent, with the range the true share lies in 95 times in 100 (the Wilson score interval).</summary>
public readonly struct WinShare
{
    public WinShare(int wins, int games)
    {
        const double z = 1.96; // standard deviations either side that hold 95%
        const double wholePercent = 100;
        if (games <= 0) throw new ArgumentOutOfRangeException(nameof(games), games, "no game was played");
        if (wins < 0 || wins > games) throw new ArgumentOutOfRangeException(nameof(wins), wins, $"not a number of wins of {games} games");

        double share = (double)wins / games, spread = z * z / games;
        double reach = z * Math.Sqrt(share * (1 - share) / games + spread / (4 * games));
        // With every game won or lost a bound is the end itself; rounding must not move it off.
        double Bound(int side) => Math.Round(wholePercent * Math.Clamp((share + spread / 2 + side * reach) / (1 + spread), 0, 1), 9);
        WinPercent = wholePercent * share;
        LowestPercent = Bound(-1);
        HighestPercent = Bound(1);
    }

    public double WinPercent { get; }
    public double LowestPercent { get; }
    public double HighestPercent { get; }

    public WinRateVerdict VerdictAgainst(WinRateTarget target)
    {
        if (LowestPercent >= target.LowestPercent && HighestPercent <= target.HighestPercent) return WinRateVerdict.WithinWanted;
        return HighestPercent < target.LowestPercent || LowestPercent > target.HighestPercent ? WinRateVerdict.OutsideWanted : WinRateVerdict.StraddlesWanted;
    }
}
