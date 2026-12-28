using System;
using System.Globalization;

namespace Game.Client.Diagnostics.Frames;

/// <summary>
/// Frame-time statistics over one reporting window (trial aid for "the camera is jerky").
/// Pure: the caller feeds it one wall-clock frame interval at a time and takes a line once per window.
/// </summary>
public sealed class FrameStats
{
    /// <summary>Wall-clock length of the reporting window.</summary>
    public const double WindowMs = 1000;
    /// <summary>A frame longer than this is counted as slow: 20 ms is a dropped frame at 60 Hz with some slack, 33 ms is a dropped frame at 30 Hz. The report column names (over20, over33) say the same numbers.</summary>
    public const double SlowFrameMs = 20, VerySlowFrameMs = 33;

    int _frameCount, _slowFrames, _verySlowFrames, _maxTicks;
    double _sumMs, _worstMs, _worstCpuMs, _windowMs;
    float _maxCamDelta;

    public double AvgMs => _frameCount == 0 ? 0 : _sumMs / _frameCount;
    public double WorstMs => _worstMs;
    public int Frames => _frameCount;
    public int Over20 => _slowFrames;
    public int Over33 => _verySlowFrames;
    public int MaxTicks => _maxTicks;
    public float MaxCamDelta => _maxCamDelta;

    /// <summary>One frame: <paramref name="ms"/> since the previous frame; <paramref name="ticks"/> world ticks stepped since then; <paramref name="camDelta"/> camera move in internal px; <paramref name="cpuMs"/> CPU time spent in Draw.</summary>
    public void Add(double ms, int ticks, float camDelta, double cpuMs = 0)
    {
        _frameCount++;
        _sumMs += ms;
        _windowMs += ms;
        if (ms > _worstMs) _worstMs = ms;
        if (cpuMs > _worstCpuMs) _worstCpuMs = cpuMs;
        if (ms > SlowFrameMs) _slowFrames++;
        if (ms > VerySlowFrameMs) _verySlowFrames++;
        if (ticks > _maxTicks) _maxTicks = ticks;
        if (camDelta > _maxCamDelta) _maxCamDelta = camDelta;
    }

    /// <summary>True once the window has covered about a second.</summary>
    public bool Due => _windowMs >= WindowMs;

    /// <summary>The report line for the window so far; resets the window.</summary>
    public string TakeLine(string extra)
    {
        string line = string.Format(CultureInfo.InvariantCulture, "FRAMES {0} avg {1:F1}ms worst {2:F1}ms over20 {3} over33 {4} maxTicks {5} camDeltaMax {6:F2}px drawCpuWorst {7:F1}ms {8}",
            _frameCount, AvgMs, _worstMs, _slowFrames, _verySlowFrames, _maxTicks, _maxCamDelta, _worstCpuMs, extra);
        Reset();
        return line;
    }

    void Reset()
    {
        _frameCount = 0;
        _slowFrames = 0;
        _verySlowFrames = 0;
        _maxTicks = 0;
        _sumMs = 0;
        _worstMs = 0;
        _worstCpuMs = 0;
        _windowMs = 0;
        _maxCamDelta = 0;
    }

    /// <summary>Short text for the on-screen overlay.</summary>
    public static string Overlay(double avg, double worst) => string.Format(CultureInfo.InvariantCulture, "AVG {0:F1} WORST {1:F1}", avg, worst);

    /// <summary>Distance from (x,z) to the nearest point; infinity if there are none.</summary>
    public static float NearestDistance(float x, float z, (float X, float Z)[] pts)
    {
        float best = float.PositiveInfinity;
        foreach (var point in pts)
        {
            float distance = MathF.Sqrt((x - point.X) * (x - point.X) + (z - point.Z) * (z - point.Z));
            if (distance < best) best = distance;
        }
        return best;
    }
}
