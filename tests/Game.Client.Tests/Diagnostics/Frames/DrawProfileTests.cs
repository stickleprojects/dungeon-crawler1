using System;
using Xunit;
using Game.Client.Diagnostics.Frames;

namespace Game.Client.Tests.Diagnostics.Frames;

public class DrawProfileTests
{
    const int Frames = 1000; // enough that one allocation in any of them would show

    [Fact]
    public void Measuring_a_frame_allocates_nothing()
    {
        var profile = new DrawProfile(TimeProvider.System);
        var totals = new DrawTotals();
        MeasureFrames(profile, totals, 1); // first use may allocate in the runtime
        long before = GC.GetAllocatedBytesForCurrentThread();
        MeasureFrames(profile, totals, Frames);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    static void MeasureFrames(DrawProfile profile, DrawTotals totals, int frames)
    {
        for (int frame = 0; frame < frames; frame++)
        {
            profile.StartFrame();
            profile.Allocations.Exclude();
            profile.Allocations.IncludeAgain();
            profile.Parts.Mark();
            profile.Parts.Lap(DrawPart.ColourPass);
            profile.EndFrame(default);
            totals.Add(profile);
        }
    }
}
