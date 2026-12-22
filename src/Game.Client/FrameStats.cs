using System;
using System.Globalization;

namespace Game.Client;

/// <summary>
/// Frame-time statistics over one reporting window (trial aid for "the camera is jerky").
/// Pure: the caller feeds it one wall-clock frame interval at a time and takes a line once per window.
/// </summary>
public sealed class FrameStats
{
    int _n, _over20, _over33, _maxTicks;
    double _sumMs, _worstMs, _worstCpu, _windowMs;
    float _maxCamDelta;

    /// <summary>Wall-clock length of the reporting window.</summary>
    public const double WindowMs = 1000;

    public double AvgMs => _n == 0 ? 0 : _sumMs / _n;
    public double WorstMs => _worstMs;
    public int Frames => _n;
    public int Over20 => _over20;
    public int Over33 => _over33;
    public int MaxTicks => _maxTicks;
    public float MaxCamDelta => _maxCamDelta;

    /// <summary>One frame: <paramref name="ms"/> since the previous frame; <paramref name="ticks"/> world ticks stepped since then; <paramref name="camDelta"/> camera move in internal px; <paramref name="cpuMs"/> CPU time spent in Draw.</summary>
    public void Add(double ms, int ticks, float camDelta, double cpuMs = 0)
    {
        _n++; _sumMs += ms; _windowMs += ms;
        if (ms > _worstMs) _worstMs = ms;
        if (cpuMs > _worstCpu) _worstCpu = cpuMs;
        if (ms > 20) _over20++;
        if (ms > 33) _over33++;
        if (ticks > _maxTicks) _maxTicks = ticks;
        if (camDelta > _maxCamDelta) _maxCamDelta = camDelta;
    }

    /// <summary>True once the window has covered about a second.</summary>
    public bool Due => _windowMs >= WindowMs;

    /// <summary>The report line for the window so far; resets the window.</summary>
    public string TakeLine(string extra)
    {
        string s = string.Format(CultureInfo.InvariantCulture, "FRAMES {0} avg {1:F1}ms worst {2:F1}ms over20 {3} over33 {4} maxTicks {5} camDeltaMax {6:F2}px drawCpuWorst {7:F1}ms {8}",
            _n, AvgMs, _worstMs, _over20, _over33, _maxTicks, _maxCamDelta, _worstCpu, extra);
        _n = _over20 = _over33 = _maxTicks = 0; _sumMs = _worstMs = _worstCpu = _windowMs = 0; _maxCamDelta = 0;
        return s;
    }

    /// <summary>Short text for the on-screen overlay.</summary>
    public static string Overlay(double avg, double worst) => string.Format(CultureInfo.InvariantCulture, "AVG {0:F1} WORST {1:F1}", avg, worst);

    /// <summary>Distance from (x,z) to the nearest point; infinity if there are none.</summary>
    public static float NearestDistance(float x, float z, (float X, float Z)[] pts)
    {
        float best = float.PositiveInfinity;
        foreach (var p in pts) { float d = MathF.Sqrt((x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z)); if (d < best) best = d; }
        return best;
    }
}
