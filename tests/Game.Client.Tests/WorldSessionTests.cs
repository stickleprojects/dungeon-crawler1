using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Core.Combat;
using Game.Client.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests;

public class WorldSessionTests
{
    const float MidAlpha = 0.5f;
    const float AlphaTolerance = 1e-4f;
    const int MaxTicksToLand = 300; // a fireball over a few tiles lands well inside this
    const int FarApartUnits = 8; // more than the teleport distance (2 units) between two hero starts
    const int AnyStepCount = 5;
    const int MaxRebuildTick = 20;

    readonly AnyInput _any;

    public WorldSessionTests(ITestOutputHelper output) => _any = new AnyInput(output);

    static void DoNothing() { }

    /// <summary>A session whose worlds are open rooms with the hero at <paramref name="heroStart"/>; every world made is recorded.</summary>
    (WorldSession Session, List<World> Worlds, List<WorldEvent> Events) Make(Vec3 heroStart, bool smooth = true, TextWriter? log = null, Action<WorldEvent>? onEvent = null)
    {
        var worlds = new List<World>();
        var events = new List<WorldEvent>();
        ulong seed = _any.AnyWorldSeed();
        var session = new WorldSession(() =>
        {
            var world = TestWorlds.OpenRoom(heroStart, seed);
            worlds.Add(world);
            return world;
        }, smooth, worldEvent =>
        {
            events.Add(worldEvent);
            onEvent?.Invoke(worldEvent);
        }, log);
        return (session, worlds, events);
    }

    Vec3 AnyHeroStart() => _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);

    /// <summary>Fire a fireball from the hero at a point a few tiles away, on the tick this hook runs.</summary>
    static Action FireFireballFrom(WorldSession session)
    {
        return () =>
        {
            var world = session.World;
            var target = new Vec3(world.Hero.Pos.X + 3f, 0f, world.Hero.Pos.Z);
            world.Submit(new SelectWeapon(WeaponKind.Fireball));
            world.Submit(new Attack(target));
        };
    }

    /// <summary>Step until a fireball has landed and the session holds its impact.</summary>
    static void StepUntilImpact(WorldSession session)
    {
        var fire = FireFireballFrom(session);
        for (int i = 0; i < MaxTicksToLand && session.Impacts.Count == 0; i++) session.Step(i == 0 ? fire : DoNothing);
        Assert.True(session.Impacts.Count > 0, "the fireball never landed; the test setup is wrong");
    }

    [Fact]
    public void ARestartInsideTheHookMeansTheNewWorldIsTheOneThatTicks()
    {
        var (session, worlds, _) = Make(AnyHeroStart());
        session.Step(() => session.Restart());
        Assert.Equal(2, worlds.Count);
        Assert.Equal(0, worlds[0].TickCount);
        Assert.Equal(1, worlds[1].TickCount);
        Assert.Same(worlds[1], session.World);
    }

    [Fact]
    public void ARestartInsideTheHookTakesThePreviousPositionsFromTheNewWorld()
    {
        // The old world starts far from the new one. If the previous positions were taken before the hook, the first frame would
        // look like a teleport and RenderPos would return the current position instead of interpolating from the new world.
        var starts = new Queue<Vec3>(new[] { new Vec3(TestWorlds.RoomMargin + 0.5f, 0f, TestWorlds.RoomMargin + 0.5f), new Vec3(TestWorlds.RoomSize - TestWorlds.RoomMargin - 0.5f, 0f, TestWorlds.RoomSize - TestWorlds.RoomMargin - 0.5f) });
        ulong seed = _any.AnyWorldSeed();
        var session = new WorldSession(() => TestWorlds.OpenRoom(starts.Dequeue(), seed), true, _ => { }, null);
        var newStart = starts.Peek();
        session.Step(() =>
        {
            session.Restart();
            var heroTarget = new Vec3(newStart.X - 2f, 0f, newStart.Z);
            session.World.Submit(new MoveTo(heroTarget));
        });
        var drawn = session.RenderPos(session.World.Hero, 0f);
        Assert.Equal(newStart.X, drawn.X, AlphaTolerance);
        Assert.NotEqual(session.World.Hero.Pos.X, drawn.X);
    }

    [Fact]
    public void TheClockOffsetIncludesTheTicksOfTheOldWorld()
    {
        var (session, _, _) = Make(AnyHeroStart());
        for (int i = 0; i < AnyStepCount; i++) session.Step(DoNothing);
        Assert.Equal(AnyStepCount, session.ShotClock);
        session.Step(() => session.Restart());
        Assert.Equal(1, session.World.TickCount);
        Assert.Equal(AnyStepCount + 1, session.ShotClock);
    }

    [Fact]
    public void RebuildStepsANewWorldToTheTickAndLeavesTheClockOffsetAlone()
    {
        var (session, worlds, _) = Make(AnyHeroStart());
        for (int i = 0; i < AnyStepCount; i++) session.Step(DoNothing);
        session.Restart(); // an offset of AnyStepCount
        int rebuildTick = _any.AnyCount(MaxRebuildTick);
        session.Rebuild(rebuildTick, DoNothing);
        Assert.Equal(rebuildTick, session.World.TickCount);
        Assert.Equal(AnyStepCount + rebuildTick, session.ShotClock);
        Assert.Equal(3, worlds.Count);
    }

    [Fact]
    public void ARebuildToTickZeroAfterARebuildToALaterTickGivesBackTheStartingWorld()
    {
        var start = AnyHeroStart();
        var (session, worlds, _) = Make(start);
        session.Rebuild(AnyStepCount, () => session.World.Submit(new MoveTo(new Vec3(start.X + 1f, 0f, start.Z))));
        var movedHero = session.World.Hero.Pos;
        Assert.NotEqual(start, movedHero);

        session.Rebuild(0, DoNothing);

        Assert.Equal(start, session.World.Hero.Pos);
        Assert.Equal(0, session.World.TickCount);
        Assert.Equal(3, worlds.Count);
    }

    [Fact]
    public void RebuildRunsTheHookOnEveryTickItSteps()
    {
        var (session, _, _) = Make(AnyHeroStart());
        int hookCalls = 0;
        session.Rebuild(AnyStepCount, () => hookCalls++);
        Assert.Equal(AnyStepCount, hookCalls);
    }

    [Fact]
    public void StepCountCountsEveryStepIncludingThoseAfterARestart()
    {
        var (session, _, _) = Make(AnyHeroStart());
        for (int i = 0; i < AnyStepCount; i++) session.Step(DoNothing);
        session.Restart();
        session.Step(DoNothing);
        Assert.Equal(AnyStepCount + 1, session.StepCount);
    }

    [Fact]
    public void AnImpactIsKeptForTheRetentionTicksAndThenDropped()
    {
        var (session, _, _) = Make(AnyHeroStart());
        StepUntilImpact(session);
        var impact = session.Impacts[0];
        while (session.World.TickCount - impact.Tick < WorldSession.ImpactRetentionTicks) session.Step(DoNothing);
        Assert.Single(session.Impacts);
        session.Step(DoNothing);
        Assert.Empty(session.Impacts);
    }

    // Breaks if a burst is not shown as a flash of fire where it went off.
    [Fact]
    public void ABurstIsKeptAsAnImpact()
    {
        var hero = new Vec3(1.5f, 0f, 0.5f);
        var session = new WorldSession(() => new World(new WorldSetup(Game.Core.Maps.TileMap.FromRows(new[] { "........" }), 1, hero,
            new[] { new EnemyPlacement(Game.Core.Entities.EntityKind.EmberWisp, new Vec3(3.5f, 0f, 0.5f)) }, Array.Empty<Vec3>(), Game.Core.Tests.Support.TestBalance.Shipped)),
            true, _ => { }, null);

        for (int i = 0; i < MaxTicksToLand && session.Impacts.Count == 0; i++) session.Step(DoNothing);

        var impact = Assert.Single(session.Impacts);
        Assert.False(impact.IsWall);
    }

    [Fact]
    public void ARestartClearsTheImpacts()
    {
        var (session, _, _) = Make(AnyHeroStart());
        StepUntilImpact(session);
        session.Restart();
        Assert.Empty(session.Impacts);
    }

    [Fact]
    public void AnImpactRecordsTheEventPositionAndWhetherItWasAWall()
    {
        var (session, _, events) = Make(AnyHeroStart());
        StepUntilImpact(session);
        var landed = events.Single(worldEvent => worldEvent.Kind == EventKind.FireballLanded);
        Assert.Equal(landed.Pos, session.Impacts[0].WorldPos);
        Assert.Equal(landed.Tick, session.Impacts[0].Tick);
        Assert.False(session.Impacts[0].IsWall);
    }

    [Fact]
    public void AMovementOverTheTeleportDistanceIsNotInterpolated()
    {
        var start = AnyHeroStart();
        var (session, _, _) = Make(start);
        session.Step(DoNothing);
        var farAway = TestWorlds.OpenRoom(new Vec3(start.X + FarApartUnits, 0f, start.Z), _any.AnyWorldSeed());
        var drawn = session.RenderPos(farAway.Hero, MidAlpha);
        Assert.Equal(farAway.Hero.Pos, drawn);
    }

    [Fact]
    public void ASmoothSessionDrawsAnEntityBetweenItsPreviousAndCurrentPosition()
    {
        var start = AnyHeroStart();
        var (session, _, _) = Make(start);
        session.Step(() => session.World.Submit(new MoveTo(new Vec3(start.X + 2f, 0f, start.Z))));
        var current = session.World.Hero.Pos;
        Assert.NotEqual(start.X, current.X);
        Assert.Equal(start.X, session.RenderPos(session.World.Hero, 0f).X, AlphaTolerance);
        Assert.Equal(current.X, session.RenderPos(session.World.Hero, 1f).X, AlphaTolerance);
        Assert.Equal((start.X + current.X) / 2f, session.RenderPos(session.World.Hero, MidAlpha).X, AlphaTolerance);
    }

    [Fact]
    public void ASessionThatIsNotSmoothDrawsTheTickPosition()
    {
        var start = AnyHeroStart();
        var (session, _, _) = Make(start, smooth: false);
        session.Step(() => session.World.Submit(new MoveTo(new Vec3(start.X + 2f, 0f, start.Z))));
        Assert.Equal(session.World.Hero.Pos, session.RenderPos(session.World.Hero, MidAlpha));
    }

    [Fact]
    public void EventsReachTheSinkInTheOrderTheWorldDrainedThem()
    {
        var (session, worlds, events) = Make(AnyHeroStart());
        StepUntilImpact(session);
        Assert.Equal(EventKind.CastStarted, events[0].Kind);
        Assert.Equal(EventKind.FireballLanded, events.Last().Kind);
        Assert.Equal(events.OrderBy(worldEvent => worldEvent.Tick).Select(worldEvent => worldEvent.Tick), events.Select(worldEvent => worldEvent.Tick));
        Assert.Equal(worlds[0].TickCount, session.World.TickCount);
    }

    [Fact]
    public void TheSinkRunsBeforeTheEventLineIsWritten()
    {
        var log = new StringWriter();
        int logLengthWhenSinkRan = -1;
        var (session, _, _) = Make(AnyHeroStart(), log: log, onEvent: _ =>
        {
            if (logLengthWhenSinkRan < 0) logLengthWhenSinkRan = log.ToString().Length;
        });
        StepUntilImpact(session);
        Assert.Equal(0, logLengthWhenSinkRan);
    }

    [Fact]
    public void EachEventIsWrittenToTheLogOnItsOwnLineWithItsFields()
    {
        var log = new StringWriter();
        var (session, _, events) = Make(AnyHeroStart(), log: log);
        StepUntilImpact(session);
        var lines = log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(events.Count, lines.Length);
        var first = events[0];
        Assert.StartsWith($"EVENT t={first.Tick} {first.Kind} e={first.EntityId} amount={first.Amount} pos=(", lines[0]);
    }

    [Fact]
    public void ASessionWithoutAnEventLogStillDeliversEventsAndImpacts()
    {
        var (session, _, events) = Make(AnyHeroStart(), log: null);
        StepUntilImpact(session);
        Assert.NotEmpty(events);
    }
}
