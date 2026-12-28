using System;

namespace Game.Client.Diagnostics.Frames;

/// <summary>
/// The parts of Draw that are timed on their own. What lies between them (camera, scene build, the aim overlay) is in the whole-Draw time
/// only, so the parts do not add up to it.
/// </summary>
public enum DrawPart
{
    ColourPass,
    NormalPass,
    HeightPass,
    LightPass,
    Glows,
    Present,
    Hud,
}

/// <summary>CPU time per <see cref="DrawPart"/> of one frame; the last finished frame stays readable while the next is timed. Allocates nothing per frame.</summary>
public sealed class PartTimer
{
    static readonly int PartCount = Enum.GetValues<DrawPart>().Length;

    readonly TimeProvider _time;
    double[] _current = new double[PartCount];
    double[] _last = new double[PartCount];
    long _lapStart;

    public PartTimer(TimeProvider time) => _time = time;

    /// <summary>CPU time of one part in the last finished frame; 0 for a part that did not run.</summary>
    public double LastMs(DrawPart part) => _last[(int)part];

    public void StartFrame() => Array.Clear(_current);

    /// <summary>The next <see cref="Lap"/> counts from now.</summary>
    public void Mark() => _lapStart = _time.GetTimestamp();

    /// <summary>Adds the time since the last mark or lap to a part, and marks again.</summary>
    public void Lap(DrawPart part)
    {
        long now = _time.GetTimestamp();
        _current[(int)part] += Timing.ElapsedMs(_lapStart, now, _time.TimestampFrequency);
        _lapStart = now;
    }

    public void EndFrame() => (_current, _last) = (_last, _current);
}
