using Game.Core.Balancing;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Game.Core;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Cameras;
using Game.Client.Diagnostics;
using Game.Client.Diagnostics.Frames;
using Game.Client.Diagnostics.Stress;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Diagnostics.Frames;

public class FrameRecorderTests
{
    const double FrameMs = 100; // ten samples fill the one-second window of FrameStats
    const int FramesPerWindow = 10;
    const int MaxScale = 8;
    const int MaxSceneMs = 40;
    const int MaxBytes = 5000;
    const float CameraPpu = 14f;
    const int CameraWidth = 390;
    const ulong AnyBalanceHash = 5;
    const ulong AnySeed = 5;
    const string MapKeysText = "map=test_room mapWidth=1 mapDepth=1";
    const double Warmup = 1;
    const double Measured = 2;
    const int StressLoad = 2;
    const int StressHeight = 176;
    const int BackBufferWidth = 2340;
    const int BackBufferHeight = 1080;
    static readonly BuildStamp Build = new("1.2.3", "abc123", "Release");

    // The first frame starts the run (STRESS_START); the summary comes on the frame that is warm-up plus measured seconds after it.
    const int FramesToFinishStress = (int)((Warmup + Measured) * 1000 / FrameMs) + 1;

    readonly AnyInput _any;
    readonly FakeClock _clock;
    readonly StringWriter _log = new();
    readonly Camera _camera = new();
    readonly WorldSession _session;
    readonly int _scale;
    readonly float _alpha;
    readonly double _stepMs;
    readonly int _lights;
    readonly int _enemies;
    readonly int _casters;
    readonly int _drawBase;
    int _takeStepMsCalls;
    readonly DrawProfile _profile;

    public FrameRecorderTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _scale = _any.AnyCount(MaxScale);
        _alpha = (float)_any.AnyFraction();
        _stepMs = _any.AnyMilliseconds(MaxSceneMs);
        _lights = _any.AnyCount(StressSpec.MaxLights);
        _enemies = _any.AnyCount(StressSpec.MaxEnemies);
        _casters = _any.AnyCount(StressSpec.MaxLights);
        _drawBase = _any.AnyMilliseconds(MaxSceneMs);
        _clock = new FakeClock(_any.AnyUtcTime()) { Timestamp = FakeClock.TicksPerSecond }; // the recorder treats timestamp 0 as "no frame yet"
        var hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        ulong seed = _any.AnyWorldSeed();
        var banshees = Enumerable.Range(0, _enemies).Select(i => new Vec3(hero.X + 1 + i, 0f, hero.Z)).ToList();
        _session = new WorldSession(() => TestWorlds.OpenRoom(hero, seed, banshees), smooth: true, _ => { }, eventLog: null);
        _camera.Configure(CameraPpu, CameraWidth, StressHeight, _scale, 1);
        _camera.Place(hero.X, hero.Z, subpixel: true);
        _profile = new DrawProfile(_clock);
    }

    FrameRecorder Make(bool enabled = true, bool logFrames = false, bool showFps = false, bool logCamera = false, MeasuredRunInfo? stress = null) =>
        new(_clock, _log, _camera, _session, enabled, logFrames, showFps, logCamera, Measure(stress), Array.Empty<(float, float)>(), _profile.Allocations);

    MeasuredRunRecorder? Measure(MeasuredRunInfo? info) =>
        info == null ? null : new MeasuredRunRecorder(_clock, _log, _session, info, _profile, () => (BackBufferWidth, BackBufferHeight));

    MeasuredRunInfo Stress(double warmup = Warmup) =>
        new(new StressSpec(_lights, _enemies), warmup, Measured, StressLoad, StressHeight, MapKeysText, AnyBalanceHash, Difficulty.Medium, AnySeed, Build, IsStress: true);

    double TakeStepMs()
    {
        _takeStepMsCalls++;
        return _stepMs;
    }

    /// <summary>One drawn frame <paramref name="msAfterPrevious"/> after the last; returns after RecordFrame, as Draw does.</summary>
    void Frame(FrameRecorder recorder, double msAfterPrevious = FrameMs, int? casters = null)
    {
        _clock.AdvanceMs(msAfterPrevious);
        recorder.RecordFrame(_clock.Timestamp, _alpha, _scale, casters ?? _casters, TakeStepMs);
    }

    string[] Lines() => _log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void NothingIsWrittenBeforeTheSecondFrame()
    {
        var recorder = Make(logFrames: true);
        Frame(recorder);
        Assert.Empty(Lines());
        Assert.Equal("", recorder.FpsText);
    }

    [Fact]
    public void OneFramesLineIsWrittenPerOneSecondWindow()
    {
        var recorder = Make(logFrames: true);
        for (int i = 0; i < FramesPerWindow; i++) Frame(recorder); // the first frame only starts the clock: nine samples
        Assert.Empty(Lines());
        Frame(recorder);
        Assert.Single(Lines());
        Assert.StartsWith("FRAMES ", Lines()[0]);
        for (int i = 0; i < FramesPerWindow; i++) Frame(recorder);
        Assert.Equal(2, Lines().Length);
    }

    // Breaks if a finished stress run puts its result on screen although no fps display was asked for, or an asked-for one stays empty.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheOverlayShowsTheFpsTextOnlyWhenTheDisplayWasAskedFor(bool showFps)
    {
        var recorder = Make(showFps: showFps, stress: Stress(warmup: 0));
        for (int frame = 0; frame < FramesToFinishStress; frame++) Frame(recorder);
        Assert.NotEqual("", recorder.FpsText);
        Assert.Equal(showFps ? recorder.FpsText : "", recorder.OverlayText);
    }

    [Fact]
    public void TheFpsTextIsUpdatedWhenTheWindowClosesEvenIfNothingIsLogged()
    {
        var recorder = Make(showFps: true);
        for (int i = 0; i <= FramesPerWindow; i++) Frame(recorder);
        Assert.Empty(Lines());
        Assert.StartsWith("AVG ", recorder.FpsText);
    }

    [Fact]
    public void WithNeitherLogNorFpsNoFrameStatisticsAreKept()
    {
        var recorder = Make();
        for (int i = 0; i <= 2 * FramesPerWindow; i++) Frame(recorder);
        Assert.Empty(Lines());
        Assert.Equal("", recorder.FpsText);
    }

    [Fact]
    public void TheFramesLineCarriesTheHeroPositionAndTheTorchDistance()
    {
        var hero0 = _session.World.Hero.Pos;
        const float torchOffsetX = 3f; // a 3-4-5 triangle, so the distance is 5 without the test repeating the formula
        const float torchOffsetZ = 4f;
        const string distanceText = "5.0";
        var torch = (X: hero0.X + torchOffsetX, Z: hero0.Z + torchOffsetZ);
        var recorder = new FrameRecorder(_clock, _log, _camera, _session, true, true, false, false, null, new[] { torch }, _profile.Allocations);
        for (int i = 0; i <= FramesPerWindow; i++) Frame(recorder);
        var hero = _session.World.Hero.Pos;
        Assert.Contains($"torchDist {distanceText}", Lines()[0]);
        Assert.Contains($"hero ({hero.X.ToString("F1", CultureInfo.InvariantCulture)},{hero.Z.ToString("F1", CultureInfo.InvariantCulture)})", Lines()[0]);
    }

    [Fact]
    public void ARecorderThatIsNotEnabledWritesNothingAndNeverReadsTheStepTime()
    {
        var recorder = Make(enabled: false, logFrames: true, showFps: true, logCamera: true, stress: Stress());
        for (int i = 0; i <= 2 * FramesPerWindow; i++) Frame(recorder);
        Assert.Empty(Lines());
        Assert.Equal("", recorder.FpsText);
        Assert.Equal(0, _takeStepMsCalls);
    }

    [Fact]
    public void TheCameraLineIsWrittenOnEveryFrameWhenAskedFor()
    {
        var recorder = Make(logCamera: true);
        int frames = _any.AnyCount(FramesPerWindow);
        for (int i = 0; i < frames; i++) Frame(recorder);
        Assert.Equal(frames, Lines().Count(line => line.StartsWith("CAM ", StringComparison.Ordinal)));
    }

    [Fact]
    public void TheCameraLineGivesTheWallClockTimeInMillisecondsOfTheClockItWasGiven()
    {
        var recorder = Make(logCamera: true);
        Frame(recorder);
        long expectedMs = _clock.Timestamp * 1000 / FakeClock.TicksPerSecond; // the clock has not moved since the frame
        Assert.EndsWith($" t {expectedMs}", Lines()[0]);
    }

    [Fact]
    public void ThereIsNoCameraLineUnlessAskedFor()
    {
        var recorder = Make(logFrames: true);
        for (int i = 0; i <= FramesPerWindow; i++) Frame(recorder);
        Assert.DoesNotContain(Lines(), line => line.StartsWith("CAM ", StringComparison.Ordinal));
    }

    [Fact]
    public void TheStepTimeIsTakenOncePerFrameAndOnlyInAStressRun()
    {
        var stress = Make(stress: Stress());
        int frames = _any.AnyCount(FramesPerWindow);
        for (int i = 0; i < frames; i++) Frame(stress);
        Assert.Equal(frames, _takeStepMsCalls);
        _takeStepMsCalls = 0;
        var notStress = Make(logFrames: true);
        for (int i = 0; i < frames; i++) Frame(notStress);
        Assert.Equal(0, _takeStepMsCalls);
    }

    [Fact]
    public void AStressRunWithoutLogOrFpsNeverUpdatesTheDrawTimeItsSamplesUse()
    {
        // Pins today's quirk (ROADMAP): the draw time is stored for the samples only while the frame statistics are on.
        var recorder = Make(stress: Stress(warmup: 0));
        for (int frame = 0; frame < FramesToFinishStress; frame++)
        {
            Frame(recorder);
            recorder.DrawFinished(_drawBase + frame);
        }
        var summary = Lines().Single(line => line.StartsWith("STRESS_SUMMARY ", StringComparison.Ordinal));
        Assert.Contains("drawCpuAvg=0.00 ", summary);
    }

    [Fact]
    public void ASampleUsesTheDrawTimeThatWasCapturedWhenTheFrameBeforeWasRecorded()
    {
        // Pins today's timing: the draw time of frame n reaches a sample on frame n + 2, because it is stored when frame n + 1 is recorded
        // (and only while the frame statistics are on).
        var recorder = Make(showFps: true, stress: Stress(warmup: 0));
        var drawMs = new List<double>();
        int frames = (int)(Measured * 1000 / FrameMs) + 1;
        for (int frame = 0; frame < frames; frame++)
        {
            Frame(recorder);
            double thisFrame = _drawBase + frame;
            drawMs.Add(thisFrame);
            recorder.DrawFinished(thisFrame);
        }
        var summary = Lines().Single(line => line.StartsWith("STRESS_SUMMARY ", StringComparison.Ordinal));
        // Samples are frames 1..N; the sample on frame k holds the draw time of frame k - 2 (0 before there was one).
        var expected = Enumerable.Range(1, frames - 1).Select(k => k >= 2 ? drawMs[k - 2] : 0.0).ToList();
        Assert.Contains($"drawCpuAvg={expected.Average().ToString("F2", CultureInfo.InvariantCulture)} ", summary);
        Assert.Contains($"drawCpuWorst={expected.Max().ToString("F2", CultureInfo.InvariantCulture)} ", summary);
    }

    [Fact]
    public void WhatTheRecorderItselfAllocatesIsLeftOutOfTheFramesAllocations()
    {
        long bytes = 0;
        var profile = new DrawProfile(_clock, new AllocationCounter(() => bytes, () => 0));
        var measured = new MeasuredRunRecorder(_clock, _log, _session, Stress(), profile, () => (BackBufferWidth, BackBufferHeight));
        var recorder = new FrameRecorder(_clock, _log, _camera, _session, true, false, false, false, measured, Array.Empty<(float, float)>(), profile.Allocations);
        int recorderBytes = _any.AnyCount(MaxBytes);
        profile.StartFrame();
        // The step-time callback runs inside RecordFrame, so what it "allocates" stands for the recorder's own work.
        recorder.RecordFrame(_clock.Timestamp + 1, _alpha, _scale, _casters, () => bytes += recorderBytes);
        profile.EndFrame(default);
        Assert.Equal(0, profile.Allocations.LastBytes);
    }

    [Fact]
    public void AStressRunsResultIsShownAsTheFpsText()
    {
        var recorder = Make(stress: Stress());
        for (int i = 0; i < FramesToFinishStress; i++) Frame(recorder);
        Assert.StartsWith("DONE AVG ", recorder.FpsText);
    }

    [Fact]
    public void ANormalRunsResultIsNotShownOnScreen()
    {
        var recorder = Make(stress: Stress() with { IsStress = false });
        for (int i = 0; i < FramesToFinishStress; i++) Frame(recorder);
        Assert.Equal("", recorder.FpsText);
    }
}
