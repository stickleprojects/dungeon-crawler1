using System;
using System.Globalization;
using System.Linq;
using Xunit;
using Game.Client.Diagnostics.Frames;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Diagnostics.Frames;

public class DrawTotalsTests
{
    readonly FakeClock _clock = new(DateTimeOffset.UnixEpoch);
    long _bytes;
    int _gen0;

    static string Value(DrawTotals totals, string key) => totals.Compute().Keys().Split(' ').Select(pair => pair.Split('=')).Single(pair => pair[0] == key)[1];

    /// <summary>One measured frame in which each part takes its number (from 1) times <paramref name="partMs"/>, so no two parts match.</summary>
    DrawProfile Frame(double partMs = 0, DrawCounts counts = default, long bytes = 0, int collections = 0)
    {
        var profile = new DrawProfile(_clock, new AllocationCounter(() => _bytes, () => _gen0));
        profile.StartFrame();
        profile.Parts.Mark();
        foreach (var part in Enum.GetValues<DrawPart>())
        {
            _clock.AdvanceMs(partMs * ((int)part + 1));
            profile.Parts.Lap(part);
        }
        _bytes += bytes;
        _gen0 += collections;
        profile.EndFrame(counts);
        return profile;
    }

    [Theory]
    [InlineData("colourMs", DrawPart.ColourPass)]
    [InlineData("normalMs", DrawPart.NormalPass)]
    [InlineData("heightMs", DrawPart.HeightPass)]
    [InlineData("lightMs", DrawPart.LightPass)]
    [InlineData("glowsMs", DrawPart.Glows)]
    [InlineData("presentMs", DrawPart.Present)]
    [InlineData("hudMs", DrawPart.Hud)]
    public void Each_part_of_draw_is_reported_under_its_own_key_as_its_average_per_frame(string key, DrawPart part)
    {
        var totals = new DrawTotals();
        totals.Add(Frame(partMs: 2));
        totals.Add(Frame(partMs: 4));
        Assert.Equal((3.0 * ((int)part + 1)).ToString("F3", CultureInfo.InvariantCulture), Value(totals, key));
    }

    [Theory]
    [InlineData("drawCalls", "2.0")]
    [InlineData("sprites", "3.0")]
    [InlineData("textures", "4.0")]
    [InlineData("targets", "5.0")]
    [InlineData("clears", "6.0")]
    public void Each_count_is_reported_as_its_average_under_its_own_key(string key, string expected)
    {
        var totals = new DrawTotals();
        totals.Add(Frame(counts: new DrawCounts(1, 2, 3, 4, 5)));
        totals.Add(Frame(counts: new DrawCounts(3, 4, 5, 6, 7)));
        Assert.Equal(expected, Value(totals, key));
    }

    DrawTotals ThreeFramesThatAllocate()
    {
        var totals = new DrawTotals();
        totals.Add(Frame(bytes: 100, collections: 1));
        totals.Add(Frame(bytes: 500));
        totals.Add(Frame(bytes: 300, collections: 2));
        return totals;
    }

    [Fact]
    public void Allocated_bytes_are_averaged_per_frame() => Assert.Equal("300", Value(ThreeFramesThatAllocate(), "allocAvg"));

    [Fact]
    public void The_most_allocated_by_one_frame_is_kept() => Assert.Equal("500", Value(ThreeFramesThatAllocate(), "allocMax"));

    [Fact]
    public void Collections_are_summed_over_the_run() => Assert.Equal("3", Value(ThreeFramesThatAllocate(), "gc0"));

    [Fact]
    public void With_no_frames_every_value_is_zero()
    {
        var values = new DrawTotals().Compute().Keys().Split(' ').Select(pair => pair.Split('=')[1]);
        Assert.All(values, value => Assert.Equal(0, double.Parse(value, CultureInfo.InvariantCulture)));
    }
}
