using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Diagnostics;
using Game.Client.Maps;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests;

/// <summary>Sets the static <see cref="Options"/>, so it runs in the collection of the tests that do.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class MeasuredRunFactoryTests : IDisposable
{
    const int MaxAnyHeightPx = 400;

    readonly AnyInput _any;
    readonly OptionsSnapshot _options = new();
    readonly StringWriter _log = new();
    readonly FakeClock _clock;
    readonly Level _level = LevelNamed(Rooms.LiveMap);
    readonly WorldSession _session;

    public MeasuredRunFactoryTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _clock = new FakeClock(_any.AnyUtcTime()) { Timestamp = FakeClock.TicksPerSecond }; // timestamp 0 means "no frame yet"
        ulong seed = _any.AnyWorldSeed();
        var hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        _session = new WorldSession(() => TestWorlds.OpenRoom(hero, seed), smooth: true, _ => { }, eventLog: null);
    }

    public void Dispose() => _options.Dispose();

    static Level LevelNamed(string name) => Level.Load(name, new MockFileSystem(), new EmbeddedLevelFiles());

    MeasuredRunRecorder? Make(StressWorld? stress) =>
        MeasuredRunFactory.FromOptions(_clock, _log, _level, stress, _any.AnyCount(MaxAnyHeightPx), _session, new DrawProfile(_clock), () => (0, 0));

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
        Options.LogCommands = false;
        Assert.Null(Make(stress: null));
    }

    // Breaks if a logged normal run is not measured, or is recorded as another map.
    [Fact]
    public void A_logged_normal_run_is_measured_on_its_level()
    {
        Options.LogCommands = true;
        Assert.Contains(_level.Keys(), StartLine(Make(stress: null)));
    }

    // Breaks if a stress run records the level it did not play in, or other lights and enemies than were asked for.
    [Fact]
    public void A_stress_run_is_measured_on_the_stress_room_with_the_asked_counts()
    {
        var spec = new StressSpec(_any.AnyCount(StressSpec.MaxLights), _any.AnyCount(StressSpec.MaxEnemies));
        Options.LogCommands = false;
        Options.Stress = spec;
        var stress = new StressWorld(LevelNamed(Rooms.StressMap));
        string line = StartLine(Make(stress));
        Assert.Contains($"lights={spec.Lights} enemies={spec.Enemies} ", line);
        Assert.Contains(stress.Level.Keys(), line);
    }
}
