using System;
using Game.Client.Diagnostics;
using Xunit;

namespace Game.Client.Tests.Diagnostics;

public class TimingTests
{
    [Fact]
    public void ElapsedMillisecondsAreReadFromTheFrequencyOfTheClock()
    {
        const long ticksPerSecond = 4_000;
        const long elapsedTicks = 6_000; // one and a half seconds at that frequency
        Assert.Equal(1_500.0, Timing.ElapsedMs(100, 100 + elapsedTicks, ticksPerSecond));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void AClockThatDoesNotTickIsRejectedByName(long ticksPerSecond)
    {
        var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => Timing.ElapsedMs(0, 1, ticksPerSecond));
        Assert.Equal("ticksPerSecond", thrown.ParamName);
    }
}
