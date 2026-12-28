using System;

namespace Game.Client.Tests.Support;

/// <summary>
/// The test clock (decision D7): a <see cref="TimeProvider"/> a test moves by hand. It overrides the timestamp, its frequency, the UTC time
/// and the local time zone (UTC), so <c>GetLocalNow()</c> is the same on every machine.
/// </summary>
sealed class FakeClock : TimeProvider
{
    /// <summary>A frequency that is not the real one, so a test fails if code assumes Stopwatch.Frequency or milliseconds.</summary>
    public const long TicksPerSecond = 2_000_000;

    readonly DateTimeOffset _utcNow;

    public FakeClock(DateTimeOffset utcNow) => _utcNow = utcNow;

    public long Timestamp { get; set; }

    public override long TimestampFrequency => TicksPerSecond;

    public override long GetTimestamp() => Timestamp;

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <summary>Moves the timestamp on by this many milliseconds.</summary>
    public void AdvanceMs(double milliseconds) => Timestamp += (long)Math.Round(milliseconds * TicksPerSecond / 1000.0);
}
