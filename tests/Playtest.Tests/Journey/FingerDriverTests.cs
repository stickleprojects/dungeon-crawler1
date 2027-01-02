using Game.Core.Entities;
using System;
using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Runs;
using Game.Client.Tests.Support;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Combat;
using Playtest.Journey;
using Playtest.Session;
using Xunit;

namespace Playtest.Tests.Journey;

/// <summary>The finger's gestures in the real game's first level.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class FingerDriverTests : IDisposable
{
    const float TapDistanceFromHeroUnits = 1.5f;
    const string SaveFolderPath = "/saves";
    const string RecordFolderPath = "/record";

    readonly MockFileSystem _fileSystem = new();
    readonly HeldGame _game;

    public FingerDriverTests(HeadlessDisplay display)
    {
        ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen
        _game = HeldGame.CreateFromStartScreen(JourneyCommand.DefaultSeed, SaveFolderPath, _fileSystem, new EmbeddedLevelFiles());
    }

    public void Dispose() => _game.Dispose();

    /// <summary>The first level of a new game, reached as the journeys reach it.</summary>
    DesktopGame ReachLevelOne()
    {
        var run = new JourneyRun(() => _game, new StepRecorder(_fileSystem, RecordFolderPath));
        run.StartNewGame(Difficulty.Easy);
        return run.Game;
    }

    static IReadOnlyList<PointerOutcome> PerformCommandWithFinger(DesktopGame game, Command command)
    {
        var finger = new FingerDriver(game);
        finger.Submit(command);
        var got = new List<PointerOutcome>();
        while (finger.IsGesturing)
        {
            game.StepFrame(finger.TakePointerEvent());
            got.AddRange(game.View.PointerOutcomes);
        }
        return got;
    }

    /// <summary>Breaks if a tap on a HUD button or on the floor gives the game something other than was meant.</summary>
    [Theory]
    [InlineData(WeaponKind.Melee)]
    public void AWeaponButtonTapSelectsThatWeapon(WeaponKind weapon)
    {
        var game = ReachLevelOne();

        var got = PerformCommandWithFinger(game, new SelectWeapon(weapon));

        Assert.Null(TouchCheck.Difference(new SelectWeapon(weapon), got));
    }

    [Fact]
    public void ATorchButtonTapTogglesTheTorch()
    {
        var game = ReachLevelOne();

        var got = PerformCommandWithFinger(game, new ToggleTorch());

        Assert.Null(TouchCheck.Difference(new ToggleTorch(), got));
    }

    /// <summary>Breaks if the floor under the tap is not the floor meant: the camera's projection and picking disagree.</summary>
    [Fact]
    public void AFloorTapWalksThere()
    {
        var game = ReachLevelOne();
        var hero = game.View.World.Hero.Pos;
        var command = new MoveTo(new Vec3(hero.X + TapDistanceFromHeroUnits, 0f, hero.Z));

        var got = PerformCommandWithFinger(game, command);

        Assert.Null(TouchCheck.Difference(command, got));
    }

    /// <summary>Breaks if a second command is taken while the finger is still down, and the first gesture is lost.</summary>
    [Fact]
    public void ACommandDuringAGestureThrows()
    {
        var finger = new FingerDriver(ReachLevelOne());
        finger.Submit(new ToggleTorch());

        Assert.Throws<InvalidOperationException>(() => finger.Submit(new ToggleTorch()));
    }

    /// <summary>Breaks if a target that is not in the game is tapped somewhere, and not refused.</summary>
    [Fact]
    public void AChestThatIsNotThereThrows()
    {
        var game = ReachLevelOne();

        var error = Assert.Throws<ArgumentOutOfRangeException>(() => TouchPoints.PixelFor(new OpenChest(EntityId.From(-1)), game.View));

        Assert.Equal("id", error.ParamName);
    }
}
