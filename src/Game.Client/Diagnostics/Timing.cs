using System;

namespace Game.Client.Diagnostics;

/// <summary>The one formula that turns two timestamps into milliseconds.</summary>
public static class Timing
{
    public const double MsPerSecond = 1000.0;

    /// <summary>
    /// Milliseconds between two timestamps of a clock that ticks <paramref name="ticksPerSecond"/> times a second. The multiply comes
    /// before the divide, as the frame statistics always did.
    /// </summary>
    public static double ElapsedMs(long startTimestamp, long endTimestamp, long ticksPerSecond)
    {
        if (ticksPerSecond <= 0) throw new ArgumentOutOfRangeException(nameof(ticksPerSecond), ticksPerSecond, "a clock must tick at least once a second");
        return (endTimestamp - startTimestamp) * MsPerSecond / ticksPerSecond;
    }
}
