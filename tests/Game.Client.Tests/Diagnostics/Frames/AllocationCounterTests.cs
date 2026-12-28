using System;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Diagnostics.Frames;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Diagnostics.Frames;

public class AllocationCounterTests
{
    const int MaxBytes = 5000;
    const int MaxGen0 = 4;

    readonly AnyInput _any;
    readonly AllocationCounter _counter;
    long _bytesSoFar;
    int _gen0SoFar;

    public AllocationCounterTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _bytesSoFar = _any.AnyCount(MaxBytes); // the runtime's counters do not start at zero
        _gen0SoFar = _any.AnyCount(MaxGen0);
        _counter = new AllocationCounter(() => _bytesSoFar, () => _gen0SoFar);
    }

    [Fact]
    public void Bytes_allocated_while_excluded_are_not_counted()
    {
        int before = _any.AnyCount(MaxBytes);
        int after = _any.AnyCount(MaxBytes);
        _counter.StartFrame();
        _bytesSoFar += before;
        _counter.Exclude();
        _bytesSoFar += _any.AnyCount(MaxBytes);
        _counter.IncludeAgain();
        _bytesSoFar += after;
        _counter.EndFrame();
        Assert.Equal(before + after, _counter.LastBytes);
    }

    [Fact]
    public void Collections_while_excluded_are_not_counted()
    {
        int counted = _any.AnyCount(MaxGen0);
        _counter.StartFrame();
        _gen0SoFar += counted;
        _counter.Exclude();
        _gen0SoFar += _any.AnyCount(MaxGen0);
        _counter.IncludeAgain();
        _counter.EndFrame();
        Assert.Equal(counted, _counter.LastGen0Collections);
    }

    [Fact]
    public void Excluding_twice_throws()
    {
        _counter.StartFrame();
        _counter.Exclude();
        Assert.Throws<InvalidOperationException>(_counter.Exclude);
    }

    [Fact]
    public void Including_again_without_having_excluded_throws()
    {
        _counter.StartFrame();
        Assert.Throws<InvalidOperationException>(_counter.IncludeAgain);
    }

    [Fact]
    public void Ending_a_frame_that_is_excluded_throws()
    {
        _counter.StartFrame();
        _counter.Exclude();
        Assert.Throws<InvalidOperationException>(_counter.EndFrame);
    }
}
