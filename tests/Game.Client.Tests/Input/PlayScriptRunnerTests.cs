using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Client.Cameras;
using Game.Client.Input;
using Game.Client.Rendering.Overlay;
using Game.Client.Rendering.Scene;
using Game.Client.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Input;

public class PlayScriptRunnerTests
{
    const float TestPpu = 14f;
    const int InternalWidth = 192;
    const int InternalHeight = 128;
    const int Scale = 4;
    const float Density = 1f;
    const float ApartUnits = 2f;
    const int Width = InternalWidth * Scale;
    const int Height = InternalHeight * Scale;

    readonly AnyInput _any;
    readonly Vec3 _hero;
    readonly Camera _camera = new();
    readonly StringWriter _log = new();
    readonly List<(PointerPhase Phase, int X, int Y)> _presses = new();
    WorldSession _session = null!;

    public PlayScriptRunnerTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        _camera.Configure(TestPpu, InternalWidth, InternalHeight, Scale, 0);
        _camera.Place(_hero.X, _hero.Z, false);
    }

    PlayScriptRunner Make(IReadOnlyList<ScriptStep> script, bool swordOnly = false, Vec3[]? chests = null)
    {
        ulong seed = _any.AnyWorldSeed();
        _session = new WorldSession(() => TestWorlds.OpenRoom(_hero, seed, chests: chests, swordOnly: swordOnly), smooth: false, _ => { }, eventLog: null);
        return new PlayScriptRunner(script, _session, _camera, () => (Width, Height), Density, () => 0, () => 0f, _log,
            (phase, x, y) => _presses.Add((phase, x, y)));
    }

    static IReadOnlyList<ScriptStep> Script(string text) => PlayScriptParser.Parse(text);

    void Step(PlayScriptRunner runner, int ticks)
    {
        for (int i = 0; i < ticks; i++) _session.Step(runner.Tick);
    }

    /// <summary>A floor point beside the hero, as the script words it, and the pixel the camera shows it at.</summary>
    (string Target, int X, int Y) FloorBesideHero()
    {
        float x = _hero.X + ApartUnits, z = _hero.Z;
        var (px, py) = _camera.WorldToScreen(x, 0f, z, Width, Height);
        return (FormattableString.Invariant($"floor@{x},{z}"), (int)MathF.Round(px), (int)MathF.Round(py));
    }

    InputFormatException Failure(string script, bool swordOnly = false)
    {
        var runner = Make(Script(script), swordOnly);
        return Assert.Throws<InputFormatException>(() => Step(runner, 1));
    }

    // Breaks if a tap is not released, is released on another tick, or lands elsewhere than the camera shows the target.
    [Fact]
    public void ATapPressesTheTargetAndReleasesItOnTheNextTick()
    {
        var floor = FloorBesideHero();
        var runner = Make(Script($"0,tap,{floor.Target}"));

        Step(runner, 1);
        Assert.Equal(new[] { (PointerPhase.Down, floor.X, floor.Y) }, _presses);

        Step(runner, 1);
        Assert.Equal(new[] { (PointerPhase.Down, floor.X, floor.Y), (PointerPhase.Up, floor.X, floor.Y) }, _presses);
    }

    // Breaks if a step runs before its tick, or a step without a target does not reuse the last point.
    [Fact]
    public void AStepWithoutATargetRepeatsTheLastPointOnItsOwnTick()
    {
        var floor = FloorBesideHero();
        var runner = Make(Script($"0,down,{floor.Target};2,up"));

        Step(runner, 2);
        Assert.Single(_presses);

        Step(runner, 1);
        Assert.Equal((PointerPhase.Up, floor.X, floor.Y), _presses[^1]);
    }

    // Breaks if a button target stops landing on the HUD's button.
    [Fact]
    public void AButtonTargetIsTheCentreOfThatButton()
    {
        var rect = HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), Width, Height, Density, 0);
        var runner = Make(Script("0,down,btn:fire"));

        Step(runner, 1);

        Assert.Equal(new[] { (PointerPhase.Down, rect.CenterX, rect.CenterY) }, _presses);
    }

    // Breaks if an entity target stops landing on the middle of the thing's body.
    [Fact]
    public void AnEntityTargetIsTheMiddleOfItsBody()
    {
        var chest = new Vec3(_hero.X + ApartUnits, 0f, _hero.Z);
        var (x, y) = _camera.WorldToScreen(chest.X, ChestShape.CentreHeightUnits, chest.Z, Width, Height);
        var runner = Make(Script("0,down,chest"), chests: [chest]);

        Step(runner, 1);

        Assert.Equal(new[] { (PointerPhase.Down, (int)MathF.Round(x), (int)MathF.Round(y)) }, _presses);
    }

    // Breaks if the torch target stops landing on the HUD's torch button.
    [Fact]
    public void TheTorchTargetIsTheCentreOfTheTorchButton()
    {
        var rect = HudLayout.TorchButtonRect(Width, Height, Density, 0);
        var runner = Make(Script("0,down,btn:torch"));

        Step(runner, 1);

        Assert.Equal(new[] { (PointerPhase.Down, rect.CenterX, rect.CenterY) }, _presses);
    }

    // Breaks if the tap of a target that is not there is skipped instead of stopping the run, naming the step.
    [Fact]
    public void AnEnemyTargetWithNoEnemyNamesTheStep()
    {
        Assert.Equal(PlayScriptParser.TargetProperty(0), Failure("0,tap,banshee").Property);
    }

    // Breaks if a repeat with nothing to repeat presses a made-up point.
    [Fact]
    public void ARepeatWithNoEarlierPointNamesTheStep()
    {
        Assert.Equal(PlayScriptParser.TargetProperty(0), Failure("0,up").Property);
    }

    // Breaks if a script can press a button the HUD does not draw.
    [Fact]
    public void AButtonForAWeaponTheHeroDoesNotCarryNamesTheStep()
    {
        Assert.Equal(PlayScriptParser.TargetProperty(0), Failure("0,tap,btn:fire", swordOnly: true).Property);
    }
}
