using Game.Core;
using Game.Client.Input;
using Game.Client.Rendering.Overlay;
using Game.Client.Runs;
using Game.Core.Combat;
using Game.Core.Entities;
using Playtest.Session;
using Playtest.Gates;
using Xunit;

namespace Playtest.Tests.Gates;

public class ClicksLandGateTests
{
    const int Width = 1024, Height = 704, EnemyId = 2, ChestId = 1, EnemyX = 500, EnemyY = 300, ChestX = 200, ChestY = 300;
    const float Radius = 20f, Density = 1f;

    static readonly WeaponKind[] _bothWeapons = [WeaponKind.Melee, WeaponKind.Fireball], _swordOnly = [WeaponKind.Melee];

    readonly ClicksLandGate _gate = new(Density);
    static readonly HeldPicture _picture = new(Width, Height, []);

    static HeldFacts Facts(CommandOrder order = CommandOrder.None, int target = -1, WeaponKind weapon = WeaponKind.Melee, bool torch = false,
        int enemyHp = 12, bool opened = false, WorldOutcome outcome = WorldOutcome.Playing, bool enemyAlive = true) =>
        new(1, 1, outcome, 30, 0, order, target, weapon, _bothWeapons, torch,
        [
            new HeldThing(ChestId, EntityKind.Chest, 1, true, opened, ChestX, ChestY, Radius, Radius),
            new HeldThing(EnemyId, EntityKind.Banshee, enemyHp, enemyAlive, false, EnemyX, EnemyY, Radius, Radius),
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

    /// <summary>Breaks if a fire-staff tap, which walks to the enemy, is counted as a miss, or a sword tap that only walks is not.</summary>
    [Fact]
    public void WithTheFireStaffATapThatWalksCountsAsLanding()
    {
        var staff = Facts(weapon: WeaponKind.Fireball);

        Assert.Null(TapTimes(ClicksLandGate.MissLimit, EnemyX, EnemyY, staff, Facts(CommandOrder.Move, weapon: WeaponKind.Fireball)));
        Assert.NotNull(TapTimes(ClicksLandGate.MissLimit, EnemyX, EnemyY, Facts(), Facts(CommandOrder.Move)));
    }

    /// <summary>Breaks if an instant cast, waiting or already thrown, is counted as a miss.</summary>
    [Fact]
    public void WithTheFireStaffATapThatThrowsAtOnceCountsAsLanding()
    {
        var staff = Facts(weapon: WeaponKind.Fireball);

        Assert.Null(TapTimes(ClicksLandGate.MissLimit, EnemyX, EnemyY, staff, Ordered(staff, CommandOrder.InstantCast, EnemyId)));
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, EnemyX, EnemyY, staff, staff with { HeroCooldown = 1 }));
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

    /// <summary>Breaks if the empty place of a weapon the hero has not found is still judged as its button: a tap there walks.</summary>
    [Fact]
    public void WithoutTheStaffATapWhereItsButtonWouldBeIsNotAButtonTap()
    {
        var rect = HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), Width, Height, Density, 0);
        var swordOnly = Facts() with { Carried = _swordOnly };

        Assert.Null(TapTimes(ClicksLandGate.MissLimit, rect.CenterX, rect.CenterY, swordOnly, swordOnly with { Order = CommandOrder.Move }));
    }

    /// <summary>Breaks if the empty place swallows taps: an enemy seen there takes them, so one that does nothing is a miss.</summary>
    [Fact]
    public void WithoutTheStaffAnEnemyWhereItsButtonWouldBeIsStillJudged()
    {
        var rect = HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), Width, Height, Density, 0);
        var swordOnly = Facts() with
        {
            Carried = _swordOnly,
            Things = [new HeldThing(EnemyId, EntityKind.Banshee, 12, true, false, rect.CenterX, rect.CenterY, Radius, Radius)],
        };

        Assert.Null(TapTimes(ClicksLandGate.MissLimit, rect.CenterX, rect.CenterY, swordOnly, Ordered(swordOnly, CommandOrder.Attack, EnemyId)));
        Assert.NotNull(TapTimes(ClicksLandGate.MissLimit, rect.CenterX, rect.CenterY, swordOnly, swordOnly));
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
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, EnemyX, EnemyY, Facts(outcome: WorldOutcome.HeroDead), Facts()));
        Assert.Null(TapTimes(ClicksLandGate.MissLimit, EnemyX, EnemyY, Facts(outcome: WorldOutcome.LevelCleared), Facts()));
    }

    const int TallId = 3, FarTallId = 4;
    /// <summary>A body twice as tall as it is wide.</summary>
    const float TallHalfHeight = Radius * 2;

    /// <summary>A tap inside the circle of <paramref name="under"/>, with a second thing whose body covers it from below, outside that thing's circle.</summary>
    static (HeldFacts Before, int X, int Y) Overlap(EntityKind under, EntityKind tall)
    {
        var facts = new HeldFacts(1, 1, WorldOutcome.Playing, 30, 0, CommandOrder.None, -1, WeaponKind.Melee, _bothWeapons, false,
        [
            new HeldThing(ChestId, under, 1, true, false, ChestX, ChestY, Radius, Radius),
            new HeldThing(TallId, tall, 12, true, false, ChestX, ChestY + TallHalfHeight, Radius, TallHalfHeight),
            new HeldThing(FarTallId, tall, 12, true, false, EnemyX, EnemyY, Radius, TallHalfHeight),
        ]);
        return (facts, ChestX, ChestY + (int)Radius / 2);
    }

    static HeldFacts Ordered(HeldFacts facts, CommandOrder order, int target) => facts with { Order = order, OrderTargetId = target };

    /// <summary>Breaks if a tap on a chest that a tall enemy stands over, which the game gives to the enemy, counts as a miss.</summary>
    [Fact]
    public void AnEnemyWhoseBodyCoversATappedChestMayTakeTheTap()
    {
        var (before, x, y) = Overlap(EntityKind.Chest, EntityKind.HollowWarden);

        Assert.Null(TapTimes(ClicksLandGate.MissLimit, x, y, before, Ordered(before, CommandOrder.Attack, TallId)));
    }

    /// <summary>Breaks if a tap where two enemies overlap, which the game gives to the nearer one, is judged against the other alone.</summary>
    [Fact]
    public void EitherOfTwoOverlappingEnemiesMayTakeTheTap()
    {
        var (before, x, y) = Overlap(EntityKind.GnashingCoffer, EntityKind.Banshee);

        Assert.Null(TapTimes(ClicksLandGate.MissLimit, x, y, before, Ordered(before, CommandOrder.Attack, TallId)));
    }

    /// <summary>Breaks if an order for an enemy somewhere else, not under the tap, is taken for a tap that landed.</summary>
    [Fact]
    public void AnEnemyThatIsNotUnderTheTapMayNotTakeIt()
    {
        var (before, x, y) = Overlap(EntityKind.Chest, EntityKind.HollowWarden);

        Assert.NotNull(TapTimes(ClicksLandGate.MissLimit, x, y, before, Ordered(before, CommandOrder.Attack, FarTallId)));
    }

    /// <summary>Breaks if a tap on an enemy that opens a chest beside it passes: the game gives an enemy the tap before a chest.</summary>
    [Fact]
    public void AChestMayNotTakeATapOnAnEnemy()
    {
        var (before, x, y) = Overlap(EntityKind.Banshee, EntityKind.Chest);

        Assert.NotNull(TapTimes(ClicksLandGate.MissLimit, x, y, before, Ordered(before, CommandOrder.OpenChest, TallId)));
    }

    /// <summary>Breaks if a held finger, which may aim for as long as it likes, is judged.</summary>
    [Fact]
    public void OnlyTapsAreJudged()
    {
        var down = new Turn(new PlayerInput.Pointer(ScriptAction.Down, EnemyX, EnemyY), Facts(), Facts(), _picture, []);

        for (int turn = 0; turn < ClicksLandGate.MissLimit; turn++) Assert.Null(_gate.Check(down));
    }
}
