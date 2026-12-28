using Game.Client.Rendering.Overlay;
using Game.Client.Runs;
using Game.Core.Combat;
using Playtest.Tests.Support;
using Playtest.Gates;
using Xunit;

namespace Playtest.Tests.Gates;

public class SightingsTests
{
    const float Density = 1f;

    readonly FakeGame _game = new();

    System.Collections.Generic.IReadOnlyList<Sighting> Take()
    {
        _game.Frame(new HeldStep(Look: true));
        return Sightings.Take(_game, Density);
    }

    /// <summary>Breaks if what an enemy adds to the picture is not counted.</summary>
    [Fact]
    public void AnEnemyThatIsDrawnChangesItsPixels()
    {
        var sighting = Assert.Single(Take());

        Assert.Equal(FakeGame.EnemyPixels, sighting.ChangedPixels);
    }

    /// <summary>Breaks if an enemy that is not drawn is taken to show.</summary>
    [Fact]
    public void AnEnemyThatIsNotDrawnChangesNothing()
    {
        _game.InvisibleEnemy = true;

        Assert.Equal(0, Assert.Single(Take()).ChangedPixels);
    }

    /// <summary>Breaks if a dead enemy is expected to show.</summary>
    [Fact]
    public void ADeadEnemyIsNotLookedFor()
    {
        _game.DiesAtTick = 1;
        _game.Frame(new HeldStep(Advance: true));

        Assert.Empty(Take());
    }

    /// <summary>Breaks if an enemy outside the picture is expected to show.</summary>
    [Fact]
    public void AnEnemyOffTheScreenIsNotLookedFor()
    {
        _game.EnemyShift = FakeGame.Width;

        Assert.Empty(Take());
    }

    /// <summary>Breaks if an enemy under a weapon button is expected to show, or one where a button is not drawn is not looked for.</summary>
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void AWeaponButtonHidesAnEnemyOnlyWhileTheWeaponIsCarried(bool hasStaff, int lookedFor)
    {
        var button = HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), FakeGame.Width, FakeGame.Height, Density, 0);
        _game.EnemyAt = (button.CenterX, button.CenterY);
        _game.Carried = hasStaff ? [WeaponKind.Melee, WeaponKind.Fireball] : [WeaponKind.Melee];

        Assert.Equal(lookedFor, Take().Count);
    }

    /// <summary>Breaks if the frames drawn to compare move time on, or leave the enemy out of the last one.</summary>
    [Fact]
    public void LookingPassesNoTimeAndLeavesTheWholeFrame()
    {
        _game.Frame(new HeldStep(Look: true));
        var before = _game.Picture;

        Sightings.Take(_game, Density);

        Assert.Empty(_game.Steps);
        Assert.Equal(before.Pixels, _game.Picture.Pixels);
    }

    /// <summary>Breaks if an enemy that only a wall covers is taken for one that is not drawn.</summary>
    [Fact]
    public void AnEnemyBehindAWallStillCounts()
    {
        _game.EnemyBehindWall = true;

        Assert.Equal(FakeGame.EnemyPixels, Assert.Single(Take()).ChangedPixels);
    }

    /// <summary>Breaks if the frame left drawn has no walls.</summary>
    [Fact]
    public void TheLastFrameDrawnHasItsWalls()
    {
        _game.EnemyBehindWall = true;
        _game.Frame(new HeldStep(Look: true));
        var before = _game.Picture;

        Sightings.Take(_game, Density);

        Assert.Equal(before.Pixels, _game.Picture.Pixels);
    }
}
