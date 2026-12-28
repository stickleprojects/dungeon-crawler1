using System;

namespace Game.Client.Diagnostics.Frames;

/// <summary>
/// Bytes allocated and gen0 collections during one frame, without the excluded stretches; the last finished frame stays readable while the next
/// is counted. Calls out of order throw, so nothing is counted twice. Allocates nothing per frame.
/// </summary>
public sealed class AllocationCounter
{
    readonly Func<long> _allocatedBytes;
    readonly Func<int> _gen0Count;
    long _bytesStart;
    int _gen0Start;
    long _bytes;
    int _gen0;

    /// <param name="allocatedBytes">Bytes allocated so far; null reads this thread's counter.</param>
    /// <param name="gen0Count">Gen0 collections so far; null asks the runtime.</param>
    public AllocationCounter(Func<long>? allocatedBytes = null, Func<int>? gen0Count = null)
    {
        _allocatedBytes = allocatedBytes ?? GC.GetAllocatedBytesForCurrentThread;
        _gen0Count = gen0Count ?? (static () => GC.CollectionCount(0));
    }

    public long LastBytes { get; private set; }

    public int LastGen0Collections { get; private set; }

    /// <summary>True between <see cref="StartFrame"/> and <see cref="EndFrame"/>, outside an excluded stretch.</summary>
    public bool IsCounting { get; private set; }

    public void StartFrame()
    {
        _bytes = 0;
        _gen0 = 0;
        IsCounting = false; // a frame that threw part way is simply dropped
        IncludeAgain();
    }

    /// <summary>Stops counting (the diagnostics' own work follows) until <see cref="IncludeAgain"/>.</summary>
    public void Exclude()
    {
        if (!IsCounting) throw new InvalidOperationException("allocations are not being counted");
        IsCounting = false;
        _bytes += _allocatedBytes() - _bytesStart;
        _gen0 += _gen0Count() - _gen0Start;
    }

    public void IncludeAgain()
    {
        if (IsCounting) throw new InvalidOperationException("allocations are already being counted");
        IsCounting = true;
        _bytesStart = _allocatedBytes();
        _gen0Start = _gen0Count();
    }

    public void EndFrame()
    {
        Exclude();
        LastBytes = _bytes;
        LastGen0Collections = _gen0;
    }
}
