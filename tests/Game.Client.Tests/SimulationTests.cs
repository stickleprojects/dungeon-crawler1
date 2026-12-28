using System;
using System.Collections.Generic;
using Game.Core;
using Game.Client.Commands;
using Game.Client.Rendering.Sprites;
using Game.Client.Runs;
using Game.Core.Combat;
using Game.Client.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests;

public class SimulationTests
{
    const string AnimationEvent = "animation event";
    const string AnimationReset = "animation reset";
    const string CommandsEvent = "commands event";
    const string CommandsRestart = "commands restart";
    const int MaxAnyStepCount = 5;
    const float TargetDistanceUnits = 3f;

    readonly AnyInput _any;
    readonly List<string> _calls = new();
    readonly List<World> _worlds = new();
    readonly StepCadence _cadence = new(new FakeClock(DateTimeOffset.UnixEpoch));
    readonly Simulation _simulation;
    readonly FakeCommands _commands;

    public SimulationTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        var heroStart = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        ulong seed = _any.AnyWorldSeed();
        _simulation = new Simulation(() =>
        {
            var world = TestWorlds.OpenRoom(heroStart, seed);
            _worlds.Add(world);
            return world;
        }, smooth: true, new FakeAnimation(_calls), _cadence, eventLog: null);
        _commands = new FakeCommands(_calls);
    }

    sealed class FakeAnimation(List<string> calls) : IAnimationState
    {
        public void OnEvent(WorldEvent worldEvent) => calls.Add(AnimationEvent);

        public void Reset() => calls.Add(AnimationReset);
    }

    /// <summary>Records what the simulation asks of it; <see cref="OnSubmit"/> is the input of the next tick.</summary>
    sealed class FakeCommands(List<string> calls) : CommandSource
    {
        public Action OnSubmit { get; set; } = () => { };

        public override void Submit() => OnSubmit();

        public override void OnWorldEvent(WorldEvent worldEvent) => calls.Add(CommandsEvent);

        public override void Restart() => calls.Add(CommandsRestart);
    }

    /// <summary>Throw a fireball, which raises an event on the tick it is submitted to.</summary>
    void ThrowFireball()
    {
        var world = _simulation.Session.World;
        world.Submit(new SelectWeapon(WeaponKind.Fireball));
        world.Submit(new Attack(new Vec3(world.Hero.Pos.X + TargetDistanceUnits, 0f, world.Hero.Pos.Z)));
    }

    /// <summary>The next submit restarts the simulation, as a tap after death does; later submits are empty.</summary>
    void RestartOnNextSubmit(Action thenOnNewWorld)
    {
        _commands.OnSubmit = () =>
        {
            _commands.OnSubmit = () => { };
            _simulation.Restart();
            thenOnNewWorld();
        };
    }

    void Drive() => _simulation.SetCommandSource(_commands);

    // Breaks if the tick runs before the input is in, or the input is never asked for: a press would act a tick late or not at all.
    [Fact]
    public void AStepTakesTheCommandsInputBeforeTheWorldTicks()
    {
        Drive();
        int tickAtSubmit = -1;
        _commands.OnSubmit = () => tickAtSubmit = _simulation.Session.World.TickCount;
        _simulation.Step();
        Assert.Equal(0, tickAtSubmit);
        Assert.Equal(1, _simulation.Session.World.TickCount);
    }

    // Breaks if events stop reaching the animation or the commands: no attack animation, or no death seen by the player's input.
    [Fact]
    public void AnEventIsPassedToTheAnimationAndThenTheCommands()
    {
        Drive();
        _commands.OnSubmit = ThrowFireball;
        _simulation.Step();
        Assert.Equal([AnimationEvent, CommandsEvent], _calls);
    }

    // Breaks if a restart keeps the old world: the dead hero would stay dead.
    [Fact]
    public void ARestartMakesANewWorld()
    {
        Drive();
        _simulation.Step();
        _simulation.Restart();
        Assert.Equal(2, _worlds.Count);
        Assert.Same(_worlds[1], _simulation.Session.World);
    }

    // Breaks if the old world's animations or input are carried into the new one.
    [Fact]
    public void ARestartResetsTheAnimationAndTheCommands()
    {
        Drive();
        _simulation.Restart();
        Assert.Equal([AnimationReset, CommandsRestart], _calls);
    }

    // Breaks if the time owed to the old world is stepped in the new one.
    [Fact]
    public void ARestartDropsTheStepTimeOwed()
    {
        Drive();
        _cadence.Live(GameConfig.TickSeconds * _any.AnyFraction(), () => { });
        _simulation.Restart();
        _cadence.HoldAlpha();
        Assert.Equal(0f, _cadence.Alpha);
    }

    // Breaks if the step in progress goes on with the old world after its input has replaced it.
    [Fact]
    public void ARestartInTheMiddleOfAStepTicksTheNewWorld()
    {
        Drive();
        RestartOnNextSubmit(thenOnNewWorld: () => { });
        _simulation.Step();
        Assert.Equal(0, _worlds[0].TickCount);
        Assert.Equal(1, _worlds[1].TickCount);
        Assert.Same(_worlds[1], _simulation.Session.World);
    }

    // Breaks if the reset is put off to after the step: it would wipe what the new world's first events told the animation.
    [Fact]
    public void ARestartInTheMiddleOfAStepResetsBeforeTheNewWorldsEvents()
    {
        Drive();
        RestartOnNextSubmit(thenOnNewWorld: ThrowFireball);
        _simulation.Step();
        Assert.Equal([AnimationReset, CommandsRestart, AnimationEvent, CommandsEvent], _calls);
    }

    // Breaks if a tune jump lands on another tick.
    [Fact]
    public void ARebuildStepsANewWorldToTheTick()
    {
        Drive();
        int tick = _any.AnyCount(MaxAnyStepCount);
        _simulation.RebuildTo(tick);
        Assert.Equal(2, _worlds.Count);
        Assert.Equal(tick, _simulation.Session.World.TickCount);
    }

    // Breaks if the animation is cleared after the rebuild (losing its events) or not at all (keeping the old world's).
    [Fact]
    public void ARebuildResetsTheAnimationBeforeTheRebuiltEvents()
    {
        Drive();
        _commands.OnSubmit = ThrowFireball;
        _simulation.RebuildTo(1);
        Assert.Equal([AnimationReset, AnimationEvent, CommandsEvent], _calls);
    }

    // Breaks if a simulation with nothing wired to it ticks an empty input in silence.
    [Fact]
    public void AStepBeforeACommandSourceIsNamedThrows()
    {
        Assert.Throws<InvalidOperationException>(_simulation.Step);
        Assert.Equal(0, _simulation.Session.World.TickCount);
    }

    // Breaks if a restart half happens: a new world with the old input still in it.
    [Fact]
    public void ARestartBeforeACommandSourceIsNamedThrowsAndKeepsTheWorld()
    {
        Assert.Throws<InvalidOperationException>(_simulation.Restart);
        Assert.Single(_worlds);
        Assert.Empty(_calls);
    }

    // Breaks if a rebuild replaces the world and only then finds that nothing can drive it.
    [Fact]
    public void ARebuildBeforeACommandSourceIsNamedThrowsAndKeepsTheWorld()
    {
        Assert.Throws<InvalidOperationException>(() => _simulation.RebuildTo(1));
        Assert.Single(_worlds);
        Assert.Empty(_calls);
    }

    // Breaks if a second source silently takes over from the first.
    [Fact]
    public void ASecondCommandSourceThrows()
    {
        Drive();
        Assert.Throws<InvalidOperationException>(Drive);
    }
}
