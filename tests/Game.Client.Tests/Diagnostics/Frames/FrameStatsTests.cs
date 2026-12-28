using Game.Client.Diagnostics.Frames;
using Xunit;

namespace Game.Client.Tests.Diagnostics.Frames;

public class FrameStatsTests
{
    [Fact]
    public void Counts_and_resets_per_window()
    {
        var s = new FrameStats();
        s.Add(16, 1, 0.5f); s.Add(25, 2, 1.5f); s.Add(40, 1, 0.2f);
        Assert.Equal(3, s.Frames); Assert.Equal(40, s.WorstMs); Assert.Equal(2, s.Over20); Assert.Equal(1, s.Over33);
        Assert.Equal(2, s.MaxTicks); Assert.Equal(1.5f, s.MaxCamDelta); Assert.Equal(27, s.AvgMs, 3);
        var line = s.TakeLine("x");
        Assert.Contains("FRAMES 3", line); Assert.Contains("over33 1", line);
        Assert.Equal(0, s.Frames);
    }

    [Fact]
    public void Due_after_a_second_and_nearest_torch()
    {
        var s = new FrameStats();
        for (int i = 0; i < 59; i++) s.Add(16.7, 1, 0);
        Assert.False(s.Due); s.Add(16.7, 1, 0); Assert.True(s.Due);
        Assert.Equal(5f, FrameStats.NearestDistance(0f, 0f, new[] { (3f, 4f), (10f, 0f) }), 3);
        Assert.Equal("AVG 16.7 WORST 24.1", FrameStats.Overlay(16.66, 24.1));
    }
}
