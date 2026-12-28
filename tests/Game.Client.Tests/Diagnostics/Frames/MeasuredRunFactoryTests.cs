using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Diagnostics.Frames;
using Game.Client.Diagnostics.Stress;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Diagnostics.Frames;

public sealed class MeasuredRunFactoryTests
{
    const int MaxAnyHeightPx = 400;

    readonly AnyInput _any;
    readonly StringWriter _log = new();
    readonly FakeClock _clock;
    readonly Level _level = LevelNamed(EmbeddedLevelFiles.StartMapFileName);
    readonly WorldSession _session;

    public MeasuredRunFactoryTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _clock = new FakeClock(_any.AnyUtcTime()) { Timestamp = FakeClock.TicksPerSecond }; // timestamp 0 means "no frame yet"
        ulong seed = _any.AnyWorldSeed();
        var hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        _session = new WorldSession(() => TestWorlds.OpenRoom(hero, seed), smooth: true, _ => { }, eventLog: null);
    }

    static Level LevelNamed(string name) => Level.Load(name, new MockFileSystem(), new EmbeddedLevelFiles());

    MeasuredRunRecorder? Make(StressRun? stress, bool logging, StressOptions? options = null) =>
        MeasuredRunFactory.FromOptions(options ?? new StressOptions(), new DiagnosticsOptions { LogCommands = logging }, _clock, _log, _level, stress, _any.AnyCount(MaxAnyHeightPx), _session, new DrawProfile(_clock), () => (0, 0));

    /// <summary>The line the recorder writes on its first frame, which names what is measured.</summary>
    string StartLine(MeasuredRunRecorder? recorder)
    {
        Assert.NotNull(recorder);
        recorder.Record(_clock.Timestamp, 1, 0, 0, 0, 0);
        return _log.ToString();
    }

    // Breaks if an ordinary run starts printing measurements.
    [Fact]
    public void A_normal_run_without_logging_is_not_measured()
    {
        Assert.Null(Make(stress: null, logging: false));
    }

    // Breaks if a logged normal run is not measured, or is recorded as another map.
    [Fact]
    public void A_logged_normal_run_is_measured_on_its_level()
    {
        Assert.Contains(_level.Keys(), StartLine(Make(stress: null, logging: true)));
    }

    // Breaks if a stress run records the level it did not play in, or other lights and enemies than were asked for.
    [Fact]
    public void A_stress_run_is_measured_on_the_stress_room_with_the_asked_counts()
    {
        var spec = new StressSpec(_any.AnyCount(StressSpec.MaxLights), _any.AnyCount(StressSpec.MaxEnemies));
        var stress = new StressRun(spec, new StressWorld(LevelNamed(Rooms.StressMap)));
        string line = StartLine(Make(stress, logging: false));
        Assert.Contains($"lights={spec.Lights} enemies={spec.Enemies} ", line);
        Assert.Contains(stress.Room.Level.Keys(), line);
    }
}
