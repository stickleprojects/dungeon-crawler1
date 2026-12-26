using Game.Client.Input;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Core.Combat;
using Game.Core.Entities;
using Playtest.Gates;
using Xunit;

namespace Playtest.Tests.Gates;

public class ClicksLandGateTests
{
    const int Width = 1024, Height = 704, EnemyId = 2, ChestId = 1, EnemyX = 500, EnemyY = 300, ChestX = 200, ChestY = 300;
    const float Radius = 20f, Density = 1f;

    readonly ClicksLandGate _gate = new(Density);
    static readonly HeldPicture _picture = new(Width, Height, []);

    static HeldFacts Facts(CommandOrder order = CommandOrder.None, int target = -1, WeaponKind weapon = WeaponKind.Melee, bool torch = false,
        int enemyHp = 12, bool opened = false, bool heroAlive = true, bool enemyAlive = true) =>
        new(1, 1, heroAlive, 30, order, target, weapon, torch,
        [
            new HeldThing(ChestId, EntityKind.Chest, 1, true, opened, ChestX, ChestY, Radius),
            new HeldThing(EnemyId, EntityKind.Banshee, enemyHp, enemyAlive, false, EnemyX, EnemyY, Radius),
        ]);

    GateFailure? Tap(int x, int y, HeldFacts before, HeldFacts after) =>
        _gate.Check(new Turn(new PlayerInput.Pointer(ScriptAction.Tap, x, y), before, after, _picture, []));

    GateFailure? TapTimes(int times, int x, int y, HeldFacts before, HeldFacts after)
    {
        GateFailure? failure = null;
        for (int tap = 0; tap < times; tap++) failure = Tap(x, y, before, after);
        return failure;
    }

    /// <summary>Breaks if a click that does nothing on an enemy is let through for ever.</summary>
    [Fact]
    public void TapsOnAnEnemyThatDoNothingFailAtTheLimit()
    {
        Assert.Null(TapTimes(ClicksLandGate.MissLimit - 1, EnemyX, EnemyY, Facts(), Facts()));

        Assert.Equal(ClicksLandGate.Name, Tap(EnemyX, EnemyY, Facts(), Facts())?.Gate);
    }

    /// <summary>Breaks if a click that works does not forgive the misses before it.</summary>
    [Fact]
    public void ATapThatOrdersAnAttackStartsTheCountAgain()
    {
        TapTimes(ClicksLandGate.MissLimit - 1, EnemyX, EnemyY, Facts(), Facts());
        Tap(EnemyX, EnemyY, Facts(), Facts(CommandOrder.Attack, EnemyId));

        Assert.Null(TapTimes(ClicksLandGate.MissLimit - 1, EnemyX, EnemyY, Facts(), Facts()));
    }

    /// <summary>Breaks if a hit, or an opened chest, is counted as a miss.</summary>
    [Fact]
    public void DamageOrAnOpenedChestCountsAsLanding()
    {
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, EnemyX, EnemyY, Facts(), Facts(enemyHp: 5)));
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, ChestX, ChestY, Facts(), Facts(opened: true)));
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, ChestX, ChestY, Facts(), Facts(CommandOrder.OpenChest, ChestId)));
    }

    /// <summary>Breaks if a dead weapon button passes, or one that works fails.</summary>
    [Theory]
    [InlineData(WeaponKind.Fireball)]
    [InlineData(WeaponKind.Melee)]
    public void AWeaponButtonMustSelectItsWeapon(WeaponKind button)
    {
        var rect = HudLayout.ButtonRect(HudLayout.ButtonOf(button), Width, Height, Density, 0);
        var stuck = Facts(weapon: button == WeaponKind.Melee ? WeaponKind.Fireball : WeaponKind.Melee);

        Assert.NotNull(TapTimes(ClicksLandGate.MissLimit, rect.CenterX, rect.CenterY, stuck, stuck));
        Assert.Null(Tap(rect.CenterX, rect.CenterY, stuck, Facts(weapon: button)));
    }

    /// <summary>Breaks if a torch button that does nothing passes, or one that works fails.</summary>
    [Fact]
    public void TheTorchButtonMustToggleTheTorch()
    {
        var rect = HudLayout.TorchButtonRect(Width, Height, Density, 0);

        Assert.Null(TapTimes(ClicksLandGate.MissLimit, rect.CenterX, rect.CenterY, Facts(), Facts(torch: true)));
        Assert.NotNull(TapTimes(ClicksLandGate.MissLimit, rect.CenterX, rect.CenterY, Facts(), Facts()));
    }

    /// <summary>Breaks if taps on floor, a corpse, an open chest or by a dead hero stop a run.</summary>
    [Fact]
    public void TapsThatOughtToDoNothingAreNotCounted()
    {
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, EnemyX + (int)Radius * 2, EnemyY, Facts(), Facts()));
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, EnemyX, EnemyY, Facts(enemyAlive: false), Facts()));
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, ChestX, ChestY, Facts(opened: true), Facts()));
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, EnemyX, EnemyY, Facts(heroAlive: false), Facts()));
    }

    /// <summary>Breaks if a held finger, which may aim for as long as it likes, is judged.</summary>
    [Fact]
    public void OnlyTapsAreJudged()
    {
        var down = new Turn(new PlayerInput.Pointer(ScriptAction.Down, EnemyX, EnemyY), Facts(), Facts(), _picture, []);

        for (int turn = 0; turn < ClicksLandGate.MissLimit; turn++) Assert.Null(_gate.Check(down));
    }
}
