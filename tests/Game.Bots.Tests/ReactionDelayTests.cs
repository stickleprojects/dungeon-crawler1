using System;
using System.Collections.Generic;
using Xunit;

namespace Game.Bots.Tests;

public class ReactionDelayTests
{
    static List<int?> Pass(int ticks, int count)
    {
        var delay = new ReactionDelay<int>(ticks);
        var seen = new List<int?>();
        for (int i = 0; i < count; i++) seen.Add(delay.TryPass(i, out var old) ? old : null);
        return seen;
    }

    // Breaks if a thing is acted on sooner or later than its reaction time.
    [Fact]
    public void A_sighting_comes_through_that_many_ticks_later() => Assert.Equal([null, null, null, 0, 1], Pass(ticks: 3, count: 5));

    [Fact]
    public void With_no_delay_it_comes_through_at_once() => Assert.Equal([0, 1, 2], Pass(ticks: 0, count: 3));

    [Fact]
    public void A_negative_delay_is_refused_by_name() =>
        Assert.Equal("ticks", Assert.Throws<ArgumentOutOfRangeException>(() => new ReactionDelay<int>(-1)).ParamName);
}
