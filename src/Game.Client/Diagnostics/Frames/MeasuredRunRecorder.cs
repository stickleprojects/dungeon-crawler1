using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Game.Client.Diagnostics.Stress;

namespace Game.Client.Diagnostics.Frames;

/// <summary>One measured run: prints STRESS_START on its first frame, samples after the warm-up, and prints STRESS_SUMMARY once.</summary>
public sealed class MeasuredRunRecorder
{
    const string StartPrefix = "STRESS_START ";

    readonly TimeProvider _time;
    readonly TextWriter _log;
    readonly WorldSession _session;
    readonly MeasuredRunInfo _info;
    readonly DrawProfile _profile;
    readonly Func<(int Width, int Height)> _backBuffer;
    readonly RunSummary _summary = new();
    readonly DrawTotals _drawTotals = new();
    long _startTimestamp;
    long _lastTimestamp;
    bool _done;

    /// <param name="backBuffer">Read when the summary is written, so a resized window is reported as it ended.</param>
    public MeasuredRunRecorder(TimeProvider time, TextWriter log, WorldSession session, MeasuredRunInfo info, DrawProfile profile,
        Func<(int Width, int Height)> backBuffer)
    {
        _time = time;
        _log = log;
        _session = session;
        _info = info;
        _profile = profile;
        _backBuffer = backBuffer;
    }

    /// <summary>One drawn frame. Returns the result on the frame that writes the summary of a stress run, for the screen; otherwise null.</summary>
    /// <param name="drawMs">CPU time of an earlier Draw.</param>
    public RunResult? Record(long now, int scale, int shadowCasters, double drawMs, double stepMs, double sceneMs)
    {
        double ticksToMs = Timing.MsPerSecond / _time.TimestampFrequency;
        RunResult? shown = null;
        if (_startTimestamp == 0)
        {
            _startTimestamp = now;
            _log.WriteLine(StartPrefix + InfoText(scale, shadowCasters));
        }
        else if (!_done)
        {
            double secondsSinceStart = (now - _startTimestamp) * ticksToMs / Timing.MsPerSecond;
            if (secondsSinceStart >= _info.WarmupSeconds)
            {
                _summary.Add((now - _lastTimestamp) * ticksToMs, drawMs, stepMs, sceneMs);
                _drawTotals.Add(_profile);
                if (secondsSinceStart >= _info.WarmupSeconds + _info.MeasuredSeconds) shown = Finish(scale, shadowCasters);
            }
        }
        _lastTimestamp = now;
        return shown;
    }

    RunResult? Finish(int scale, int shadowCasters)
    {
        _done = true;
        var result = _summary.Compute();
        var (width, height) = _backBuffer();
        string stamp = $"commit={_info.Build.Commit} build={_info.Build.Configuration} backbuffer={width}x{height}";
        _log.WriteLine(result.Line($"{_drawTotals.Compute().Keys()} {stamp} {InfoText(scale, shadowCasters)}"));
        return _info.IsStress ? result : null;
    }

    string InfoText(int scale, int shadowCasters) =>
        $"lights={_info.Spec.Lights} enemies={_info.Spec.Enemies} height={_info.InternalHeight} load={_info.Load} scale={scale} shadowCasters={shadowCasters}/{_session.World.Entities.Count(entity => entity.IsAlive)} {_info.MapKeys} {StressInfo.RunKeys(_info.BalanceHash, _info.Difficulty, _info.Seed)} warmup={_info.WarmupSeconds.ToString(CultureInfo.InvariantCulture)}";
}
