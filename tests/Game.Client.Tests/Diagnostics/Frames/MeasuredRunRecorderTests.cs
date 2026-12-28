using Game.Core.Balancing;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Game.Core;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Diagnostics;
using Game.Client.Diagnostics.Frames;
using Game.Client.Diagnostics.Stress;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Diagnostics.Frames;

public class MeasuredRunRecorderTests
{
    const double FrameMs = 100;
    const double Warmup = 1;
    const double Measured = 2;
    const int MaxMs = 40;
    const int MaxScale = 8;
    const int MaxSize = 4000;
    const int MaxDrawCalls = 100;
    const int StressLoad = 2;
    const int Height = 176;
    const ulong BalanceHash = 0xABCDEF;
    const ulong Seed = 12345;
    const string MapKeysText = "map=test_room mapWidth=1 mapDepth=1";
    const string StartPrefix = "STRESS_START ";
    const string SummaryPrefix = "STRESS_SUMMARY ";
    static readonly BuildStamp Build = new("1.2.3", "abc123", "Release");

    // The first frame starts the run; the summary comes on the frame that is warm-up plus measured seconds after it.
    const int FramesToFinish = (int)((Warmup + Measured) * 1000 / FrameMs) + 1;
    // The frames after the first that fall inside the warm-up.
    const int WarmupFrames = (int)(Warmup * 1000 / FrameMs);
    const int SampledFrames = FramesToFinish - WarmupFrames;

    readonly AnyInput _any;
    readonly FakeClock _clock;
    readonly StringWriter _log = new();
    readonly WorldSession _session;
    readonly DrawProfile _profile;
    readonly int _scale;
    readonly int _lights;
    readonly int _enemies;
    readonly int _casters;
    (int Width, int Height) _backBuffer;

    public MeasuredRunRecorderTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _scale = _any.AnyCount(MaxScale);
        _lights = _any.AnyCount(StressSpec.MaxLights);
        _enemies = _any.AnyCount(StressSpec.MaxEnemies);
        _casters = _any.AnyCount(StressSpec.MaxLights);
        _backBuffer = (_any.AnyCount(MaxSize), _any.AnyCount(MaxSize));
        _clock = new FakeClock(_any.AnyUtcTime()) { Timestamp = FakeClock.TicksPerSecond }; // timestamp 0 means "no frame yet"
        _profile = new DrawProfile(_clock);
        var hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        ulong seed = _any.AnyWorldSeed();
        var banshees = Enumerable.Range(0, _enemies).Select(i => new Vec3(hero.X + 1 + i, 0f, hero.Z)).ToList();
        _session = new WorldSession(() => TestWorlds.OpenRoom(hero, seed, banshees), smooth: true, _ => { }, eventLog: null);
    }

    // Breaks if a result line no longer says which balance it was measured with.
    [Fact]
    public void TheStartLineRecordsTheBalance()
    {
        Frame(Make());

        Assert.Contains(StressInfo.BalanceKey(BalanceHash), _log.ToString());
    }

    // Breaks if a result no longer says what a second run needs to meet the same enemies.
    [Fact]
    public void TheStartLineRecordsTheDifficultyAndTheSeed()
    {
        Frame(Make());

        Assert.Contains($" difficulty={Difficulty.Hard.Name()} seed={Seed} ", _log.ToString());
    }

    MeasuredRunRecorder Make() => new(_clock, _log, _session,
        new MeasuredRunInfo(new StressSpec(_lights, _enemies), Warmup, Measured, StressLoad, Height, MapKeysText, BalanceHash, Difficulty.Hard, Seed, Build, IsStress: true),
        _profile, () => _backBuffer);

    RunResult? Frame(MeasuredRunRecorder recorder, double stepMs = 0, double sceneMs = 0, int? casters = null)
    {
        _clock.AdvanceMs(FrameMs);
        return recorder.Record(_clock.Timestamp, _scale, casters ?? _casters, 0, stepMs, sceneMs);
    }

    string[] Lines() => _log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    string Summary() => Lines().Single(line => line.StartsWith(SummaryPrefix, StringComparison.Ordinal));

    [Fact]
    public void The_start_line_is_written_once_on_the_first_frame_with_the_caster_count_it_was_given()
    {
        var recorder = Make();
        Frame(recorder, casters: 0);
        Frame(recorder);
        var start = Assert.Single(Lines(), line => line.StartsWith(StartPrefix, StringComparison.Ordinal));
        Assert.Contains("shadowCasters=0/", start);
        Assert.Contains($"lights={_lights} enemies={_enemies} height={Height} load={StressLoad} scale={_scale}", start);
        Assert.Contains(MapKeysText, start);
        Assert.EndsWith("warmup=" + Warmup.ToString(CultureInfo.InvariantCulture), start);
    }

    [Fact]
    public void The_start_line_counts_the_living_entities_of_the_world()
    {
        Frame(Make());
        const int hero = 1;
        Assert.Contains($"shadowCasters={_casters}/{_enemies + hero} ", Lines()[0]);
    }

    [Fact]
    public void The_summary_is_written_once_on_the_frame_that_ends_the_measured_seconds()
    {
        var recorder = Make();
        for (int i = 0; i < FramesToFinish - 1; i++) Frame(recorder);
        Assert.DoesNotContain(Lines(), line => line.StartsWith(SummaryPrefix, StringComparison.Ordinal));
        Assert.NotNull(Frame(recorder));
        for (int i = 0; i < FramesToFinish; i++) Assert.Null(Frame(recorder));
        Assert.Single(Lines(), line => line.StartsWith(SummaryPrefix, StringComparison.Ordinal));
    }

    [Fact]
    public void No_sample_is_taken_during_the_warmup()
    {
        var recorder = Make();
        for (int i = 0; i < FramesToFinish; i++) Frame(recorder);
        Assert.Contains($"frames={SampledFrames} ", Summary());
    }

    [Fact]
    public void The_summary_averages_the_step_time_it_was_given()
    {
        var recorder = Make();
        double stepMs = _any.AnyMilliseconds(MaxMs);
        for (int i = 0; i < FramesToFinish; i++) Frame(recorder, stepMs: stepMs);
        Assert.Contains($"tickAvg={stepMs.ToString("F2", CultureInfo.InvariantCulture)} ", Summary());
    }

    [Fact]
    public void The_summary_averages_the_scene_build_time_it_was_given()
    {
        var recorder = Make();
        double sceneMs = _any.AnyMilliseconds(MaxMs);
        for (int i = 0; i < FramesToFinish; i++) Frame(recorder, sceneMs: sceneMs);
        Assert.Contains($"sceneAvg={sceneMs.ToString("F2", CultureInfo.InvariantCulture)} ", Summary());
    }

    [Fact]
    public void Only_the_draw_measurements_of_sampled_frames_are_averaged()
    {
        var recorder = Make();
        int sampled = _any.AnyCount(MaxDrawCalls);
        for (int i = 0; i < FramesToFinish; i++)
        {
            // Frames that fall in the warm-up get another count.
            _profile.StartFrame();
            _profile.EndFrame(new DrawCounts(i < WarmupFrames ? sampled + MaxDrawCalls : sampled, 0, 0, 0, 0));
            Frame(recorder);
        }
        Assert.Contains($" drawCalls={sampled.ToString("F1", CultureInfo.InvariantCulture)} ", Summary());
    }

    [Fact]
    public void The_summary_names_the_build_that_produced_it()
    {
        var recorder = Make();
        for (int i = 0; i < FramesToFinish; i++) Frame(recorder);
        Assert.Contains($" commit={Build.Commit} build={Build.Configuration} ", Summary());
    }

    [Fact]
    public void The_back_buffer_size_is_the_one_in_use_when_the_summary_is_written()
    {
        var recorder = Make();
        Frame(recorder);
        _backBuffer = (_backBuffer.Width + 1, _backBuffer.Height + 1); // the window was resized during the run
        for (int i = 1; i < FramesToFinish; i++) Frame(recorder);
        Assert.Contains($" backbuffer={_backBuffer.Width}x{_backBuffer.Height} ", Summary());
    }
}
