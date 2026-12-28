using System;

namespace Game.Client.Diagnostics.Frames;

/// <summary>One frame of Draw as measured: starts and ends the part timer and the allocation counter together and keeps the frame's draw counts.</summary>
public sealed class DrawProfile
{
    /// <param name="allocations">Null counts this thread's real allocations.</param>
    public DrawProfile(TimeProvider time, AllocationCounter? allocations = null)
    {
        Parts = new PartTimer(time);
        Allocations = allocations ?? new AllocationCounter();
    }

    public PartTimer Parts { get; }

    public AllocationCounter Allocations { get; }

    /// <summary>The draw counts of the last finished frame.</summary>
    public DrawCounts LastCounts { get; private set; }

    public void StartFrame()
    {
        Parts.StartFrame();
        Allocations.StartFrame();
    }

    public void EndFrame(DrawCounts counts)
    {
        Allocations.EndFrame();
        Parts.EndFrame();
        LastCounts = counts;
    }
}
