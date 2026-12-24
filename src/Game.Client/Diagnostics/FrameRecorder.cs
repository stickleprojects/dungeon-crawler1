using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Game.Client.Maps;
using Game.Client.Rendering;

namespace Game.Client.Diagnostics;

/// <summary>
/// Frame-timing diagnostics for live runs: the FRAMES line and the fps text, the stress run's STRESS_START and STRESS_SUMMARY lines, and
/// the CAM line. It reads the world and the camera but never changes them. Screenshot and tune runs are not recorded.
/// </summary>
public sealed class FrameRecorder
{
    const string StressStartPrefix = "STRESS_START ";
    const string StressDoneFormat = "DONE AVG {0:F1} WORST {1:F1}";

    readonly TimeProvider _time;
    readonly TextWriter _log;
    readonly Camera _camera;
    readonly WorldSession _session;
    readonly bool _enabled;
    readonly bool _logFrames;
    readonly bool _showFps;
    readonly bool _logCamera;
    readonly StressRunInfo? _stress;
    readonly (float X, float Z)[] _torchPoints;
    readonly RunSummary _stressSummary = new();

    FrameStats? _frameStats;
    long _lastFrameTimestamp;
    int _lastStepCount;
    double _lastDrawMs;
    double _prevDrawMs;
    float _prevEffectiveOx;
    float _prevEffectiveOy;
    bool _havePrevEffective;
    long _stressStartTimestamp;
    long _stressLastTimestamp;
    bool _stressDone;
    double _sceneMs;

    /// <param name="enabled">False for screenshot and tune runs: nothing is recorded or printed.</param>
    /// <param name="logFrames">Print the FRAMES line (once per window).</param>
    /// <param name="showFps">Keep the fps text up to date for the overlay.</param>
    /// <param name="logCamera">Print the CAM line every frame.</param>
    /// <param name="stress">Null when this is not a stress run.</param>
    /// <param name="torchPoints">Torch positions on the floor plane (x, z), for the distance in the FRAMES line.</param>
    public FrameRecorder(TimeProvider time, TextWriter log, Camera camera, WorldSession session, bool enabled, bool logFrames, bool showFps, bool logCamera, StressRunInfo? stress, (float X, float Z)[] torchPoints)
    {
        _time = time;
        _log = log;
        _camera = camera;
        _session = session;
        _enabled = enabled;
        _logFrames = logFrames;
        _showFps = showFps;
        _logCamera = logCamera;
        _stress = stress;
        _torchPoints = torchPoints;
    }

    /// <summary>The text the fps overlay shows; empty until the first window has closed.</summary>
    public string FpsText { get; private set; } = "";

    /// <summary>
    /// Called once per drawn frame, after the camera is placed and before the scene is drawn. <paramref name="shadowCastersLastFrame"/> is the
    /// previous frame's count (the painter writes it later in the frame), and so is the draw time. <paramref name="takeStepMs"/> is called only
    /// by a stress run, at the point where the step time since the last frame is used and zeroed.
    /// </summary>
    public void RecordFrame(long drawStart, float alpha, int scale, int shadowCastersLastFrame, Func<double> takeStepMs)
    {
        if (!_enabled) return;
        if (_stress != null) RecordStress(drawStart, scale, shadowCastersLastFrame, takeStepMs());
        if (_logCamera) LogCamera(alpha, scale);
        if (!(_logFrames || _showFps)) return;
        _frameStats ??= new FrameStats();
        if (_lastFrameTimestamp != 0) AddFrameSample(drawStart);
        _lastFrameTimestamp = drawStart;
        _lastStepCount = _session.StepCount;
        _prevEffectiveOx = _camera.EffOx;
        _prevEffectiveOy = _camera.EffOy;
        _havePrevEffective = true;
        _prevDrawMs = _lastDrawMs;
    }

    /// <summary>The time the scene build took this frame; a stress sample reads it on the next frame.</summary>
    public void SceneBuilt(double ms) => _sceneMs = ms;

    /// <summary>The time Draw took this frame; the next frame's sample reads it.</summary>
    public void DrawFinished(double ms) => _lastDrawMs = ms;

    void LogCamera(float alpha, int scale)
    {
        var heroPos = _session.RenderPos(_session.World.Hero, alpha);
        var heroFeet = _camera.ProjI(heroPos.X, 0, heroPos.Z);
        var lag = _camera.Lag(heroPos.X, heroPos.Z);
        _log.WriteLine($"CAM {_camera.PhysX(_camera.Ox)} {_camera.PhysY(_camera.Oy)} {_camera.PhysX(heroFeet.X)} {_camera.PhysY(heroFeet.Y)} lag {lag.X * scale:F1} {lag.Y * scale:F1} t {_time.GetTimestamp() * (long)Timing.MsPerSecond / _time.TimestampFrequency}");
    }

    void AddFrameSample(long now)
    {
        double frameMs = Timing.ElapsedMs(_lastFrameTimestamp, now, _time.TimestampFrequency);
        float cameraDelta = _havePrevEffective ? MathF.Max(MathF.Abs(_camera.EffOx - _prevEffectiveOx), MathF.Abs(_camera.EffOy - _prevEffectiveOy)) : 0f;
        _frameStats!.Add(frameMs, _session.StepCount - _lastStepCount, cameraDelta, _prevDrawMs);
        if (!_frameStats.Due) return;
        var heroPos = _session.World.Hero.Pos;
        float nearestTorchDistance = FrameStats.NearestDistance(heroPos.X, heroPos.Z, _torchPoints);
        string extra = string.Format(CultureInfo.InvariantCulture, "hero ({0:F1},{1:F1}) torchDist {2:F1} fireball {3} shift {4},{5}", heroPos.X, heroPos.Z, nearestTorchDistance, _session.World.Fireballs.Count > 0 ? 1 : 0, _camera.ShiftX, _camera.ShiftY);
        FpsText = FrameStats.Overlay(_frameStats.AvgMs, _frameStats.WorstMs);
        // TakeLine also resets the window, so it is called even when the line is not printed.
        string line = _frameStats.TakeLine(extra);
        if (_logFrames) _log.WriteLine(line);
    }

    string StressInfoText(int scale, int shadowCasters) =>
        $"lights={_stress!.Spec.Lights} enemies={_stress.Spec.Enemies} height={_stress.InternalHeight} load={_stress.Load} scale={scale} shadowCasters={shadowCasters}/{_session.World.Entities.Count(entity => entity.IsAlive)} {_stress.MapKeys} warmup={_stress.WarmupSeconds.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>Per frame: after the warm-up, collect frame interval, Draw CPU, tick CPU and scene-build CPU; after the measured seconds print the STRESS_SUMMARY line once.</summary>
    void RecordStress(long now, int scale, int shadowCasters, double stepMs)
    {
        double ticksToMs = Timing.MsPerSecond / _time.TimestampFrequency;
        if (_stressStartTimestamp == 0)
        {
            _stressStartTimestamp = now;
            _log.WriteLine(StressStartPrefix + StressInfoText(scale, shadowCasters));
        }
        else if (!_stressDone)
        {
            double secondsSinceStart = (now - _stressStartTimestamp) * ticksToMs / Timing.MsPerSecond;
            if (secondsSinceStart >= _stress!.WarmupSeconds) CollectStressSample(now, secondsSinceStart, ticksToMs, stepMs, scale, shadowCasters);
        }
        _stressLastTimestamp = now;
    }

    void CollectStressSample(long now, double secondsSinceStart, double ticksToMs, double stepMs, int scale, int shadowCasters)
    {
        _stressSummary.Add((now - _stressLastTimestamp) * ticksToMs, _prevDrawMs, stepMs, _sceneMs);
        if (secondsSinceStart < _stress!.WarmupSeconds + _stress.MeasuredSeconds) return;
        _stressDone = true;
        var result = _stressSummary.Compute();
        _log.WriteLine(result.Line(StressInfoText(scale, shadowCasters)));
        FpsText = string.Format(CultureInfo.InvariantCulture, StressDoneFormat, result.AvgMs, result.WorstMs);
    }
}
