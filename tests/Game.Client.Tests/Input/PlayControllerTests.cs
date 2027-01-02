using Game.Core.Items;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Cameras;
using Game.Client.Input;
using Game.Client.Rendering.Overlay;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Input;

public class PlayControllerTests
{
    // The test view: a small internal target, scaled up, so button rectangles and hit boxes land inside it.
    const float TestPpu = 14f;
    const int InternalWidth = 192;
    const int InternalHeight = 128;
    const int Scale = 4;
    const float TestDensity = 1f;
    const int MaxTicksToKill = 900; // a banshee beside the hero kills him well inside this
    const int SecondsAfterDeathToTestBanner = 10;
    const float MarkToleranceUnits = 0.25f; // a script target is projected to whole pixels (about 0.07 units at TestPpu)
    const int MaxAnyPixel = 100;
    const float ChestDistanceUnits = 2f;
    const int SecondTapTick = 100; // well after the first chest has opened
    const int InsetShiftPx = 40; // moves the buttons well clear of where they were
    const int BansheeBesideHeroUnits = 1;

    readonly AnyInput _any;

    public PlayControllerTests(ITestOutputHelper output) => _any = new AnyInput(output);

    sealed class Rig
    {
        public WorldSession Session = null!;
        public PlayController Play = null!;
        public Camera Camera = null!;
        public StringWriter Log = new();
        public List<ScriptStep> Script = new();
        public int Restarts;
        public int SafeBottom;
        public List<World> Worlds = new();

        public (int Width, int Height) ViewSize => (InternalWidth * Scale, InternalHeight * Scale);

        public ViewMap View => new(ViewSize.Width, ViewSize.Height, InternalWidth, InternalHeight);

        public (int X, int Y) Physical(Vec3 world)
        {
            var internalPoint = Camera.Proj(world.X, world.Y, world.Z);
            var physical = View.ToPhysical(internalPoint.X, internalPoint.Y);
            return ((int)MathF.Round(physical.X), (int)MathF.Round(physical.Y));
        }

        public void Tick() => Session.Step(Play.Tick);

        public string[] Lines(string prefix) => Log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Where(line => line.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
    }

    Rig Make(bool banshee = false, IEnumerable<Vec3>? chests = null, bool logPointer = true, bool logCommands = true, Vec3? heroAt = null, int? goalChest = null,
        bool swordOnly = false, int? staffChest = null, ChestContents gift = ChestContents.FireStaff, bool shadeOverLava = false)
    {
        var rig = new Rig();
        var hero = heroAt ?? _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        ulong seed = _any.AnyWorldSeed();
        var beside = new Vec3(hero.X + BansheeBesideHeroUnits, 0f, hero.Z);
        var banshees = banshee ? new[] { beside } : null;
        rig.Camera = new Camera();
        rig.Camera.Configure(TestPpu, InternalWidth, InternalHeight, Scale, 0);
        rig.Session = new WorldSession(() =>
        {
            var world = TestWorlds.OpenRoom(hero, seed, banshees, chests, goalChest, swordOnly, staffChest, gift, shadeOverLava ? beside : null);
            rig.Worlds.Add(world);
            return world;
        }, smooth: false, worldEvent => rig.Play.OnWorldEvent(worldEvent), eventLog: null);
        rig.Camera.Place(hero.X, hero.Z, false);
        rig.Play = new PlayController(rig.Session, rig.Camera, () => rig.ViewSize, TestDensity, () => rig.SafeBottom, () => 0f, (_, _) => false, rig.Script, () =>
        {
            rig.Restarts++;
            rig.Session.Restart();
            rig.Play.ResetAfterRestart();
        }, rig.Log, logPointer, logCommands);
        return rig;
    }

    static void StepUntilHeroDead(Rig rig)
    {
        for (int i = 0; i < MaxTicksToKill && !rig.Play.HeroDead; i++) rig.Tick();
        Assert.True(rig.Play.HeroDead, "the banshee did not kill the hero in time");
    }

    static void Step(Rig rig, int ticks)
    {
        for (int i = 0; i < ticks; i++) rig.Tick();
    }

    /// <summary>A physical pixel; any will do for a press the test does not aim.</summary>
    (int X, int Y) AnyPixel() => (_any.AnyCount(MaxAnyPixel), _any.AnyCount(MaxAnyPixel));

    /// <summary>The PTR line without the view and density tail: phase and position.</summary>
    static string PointerLine(string phase, (int X, int Y) at) => $"PTR {phase} at {at.X},{at.Y}";

    static string[] PointerLinesWithoutView(Rig rig) => rig.Lines("PTR").Select(line => line[..line.IndexOf(" view", StringComparison.Ordinal)]).ToArray();

    static PointerState Touch(int id, PointerPhase phase, (int X, int Y) at) => new(id, phase, at.X, at.Y);

    // ---- restart after death ----

    [Fact]
    public void ADownOneSecondAfterTheHeroDiedRestarts()
    {
        var rig = Make(banshee: true);
        StepUntilHeroDead(rig);
        Step(rig, GameConfig.TickRate);

        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, 0, 0);

        Assert.Equal(1, rig.Restarts);
    }

    // Breaks if the click that loaded a level is taken as a press in it, or if the mouse stays deaf afterwards.
    [Fact]
    public void AMouseButtonHeldFromTheStartIsNotAPressUntilItIsPressedAgain()
    {
        var rig = Make();
        rig.Play.IgnoreHeldMouseButton();

        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, 0, 0);
        int pressesWhileHeld = rig.Lines($"PTR {PointerPhase.Down}").Length;
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: false, 0, 0);
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, 0, 0);

        Assert.Equal((0, 1), (pressesWhileHeld, rig.Lines($"PTR {PointerPhase.Down}").Length));
    }

    [Fact]
    public void ADownLessThanOneSecondAfterTheHeroDiedDoesNotRestart()
    {
        var rig = Make(banshee: true);
        StepUntilHeroDead(rig);
        Step(rig, GameConfig.TickRate - 1);

        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, 0, 0);

        Assert.Equal(0, rig.Restarts);
    }

    [Fact]
    public void ADownWhileTheHeroIsAliveDoesNotRestart()
    {
        var rig = Make();
        Step(rig, GameConfig.TickRate);

        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, 0, 0);

        Assert.Equal(0, rig.Restarts);
    }

    [Fact]
    public void RestartingForgetsTheBannerAndTheMoveMark()
    {
        var rig = Make(banshee: true);
        var hero = rig.Session.World.Hero.Pos;
        rig.Script.AddRange(PlayScriptParser.Parse($"0,tap,floor@{Invariant(hero.X)},{Invariant(hero.Z + 1.5f)}"));
        rig.Tick();
        rig.Play.OnWorldEvent(new WorldEvent(rig.Session.World.TickCount, EventKind.ChestOpened, EntityId.From(_any.AnyCount(5)), null, default, 0));
        Assert.True(rig.Play.MoveMark.Tick >= 0, "the tap must have set a mark for this test to mean anything");
        Assert.Equal(ChestBanner.Opened, rig.Play.ChestBanner);

        rig.Session.Restart();
        rig.Play.ResetAfterRestart();

        Assert.Equal(ChestBanner.None, rig.Play.ChestBanner);
        Assert.True(rig.Play.MoveMark.Tick < 0);
    }

    [Fact]
    public void ATapAfterTheBansheeKilledTheHeroGivesAFreshWorldWithTheHeroAliveAtTheStart()
    {
        var start = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        var rig = Make(banshee: true, heroAt: start);
        StepUntilHeroDead(rig);
        Assert.False(rig.Session.World.Hero.IsAlive);
        var deadWorld = rig.Session.World;
        Step(rig, GameConfig.TickRate);

        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, 0, 0);

        Assert.NotSame(deadWorld, rig.Session.World);
        Assert.False(rig.Play.HeroDead);
        Assert.True(rig.Session.World.Hero.IsAlive);
        Assert.Equal(start, rig.Session.World.Hero.Pos);
        Assert.Equal(0, rig.Session.World.TickCount);
        Assert.Equal(ChestBanner.None, rig.Play.ChestBanner);
        Assert.True(rig.Play.MoveMark.Tick < 0);
    }

    [Fact]
    public void ADownRightAfterARestartDoesNotRestartAgain()
    {
        var rig = Make(banshee: true);
        StepUntilHeroDead(rig);
        Step(rig, GameConfig.TickRate);
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, 0, 0);
        Assert.Equal(1, rig.Restarts);
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: false, 0, 0);

        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, 0, 0);

        Assert.Equal(1, rig.Restarts);
    }

    // ---- the end of a won game ----

    /// <summary>A rig whose hero has just opened the goal chest beside him.</summary>
    Rig Won()
    {
        var hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        var rig = Make(chests: new[] { new Vec3(hero.X + 1f, 0f, hero.Z) }, heroAt: hero, goalChest: 0);
        Assert.True(rig.Session.World.Submit(new OpenChest(rig.Session.World.Entities.Single(e => e.Kind == EntityKind.Chest).Id)).Accepted);
        for (int i = 0; i < GameConfig.TickRate * 10 && rig.Session.World.Outcome == WorldOutcome.Playing; i++) rig.Tick();
        Assert.Equal(WorldOutcome.LevelCleared, rig.Session.World.Outcome);
        return rig;
    }

    // Breaks if a won game cannot be left, or not by the same tap as a lost one.
    [Theory]
    [InlineData(GameConfig.TickRate, 1)]
    [InlineData(GameConfig.TickRate - 1, 0)]
    public void ADownRestartsAWonGameOnlyOneSecondAfterTheWin(int ticks, int restarts)
    {
        var rig = Won();
        Step(rig, ticks);

        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, 0, 0);

        Assert.Equal(restarts, rig.Restarts);
    }

    // Breaks if "chest opened" is shown on top of the win.
    [Fact]
    public void TheGoalChestShowsNoChestBanner()
    {
        var rig = Won();

        Assert.Equal(ChestBanner.None, rig.Play.ChestBanner);
    }

    // ---- chest banner ----

    [Fact]
    public void TheChestBannerShowsAfterAChestOpensAndGoesAway()
    {
        var rig = Make();
        Assert.Equal(ChestBanner.None, rig.Play.ChestBanner);

        rig.Play.OnWorldEvent(new WorldEvent(rig.Session.World.TickCount, EventKind.ChestOpened, EntityId.From(_any.AnyCount(5)), null, default, 0));
        Assert.Equal(ChestBanner.Opened, rig.Play.ChestBanner);

        Step(rig, SecondsAfterDeathToTestBanner * GameConfig.TickRate);
        Assert.Equal(ChestBanner.None, rig.Play.ChestBanner);
    }

    // ---- chest banner, the real chain: command, hero walks, Core opens, event, banner ----

    /// <summary>A chest two units from the hero, both anywhere inside the room.</summary>
    Rig MakeWithChestNearHero()
    {
        var hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        return Make(chests: [new Vec3(hero.X, 0f, hero.Z + ChestDistanceUnits)], heroAt: hero);
    }

    /// <summary>Steps until the chest has opened and the banner has gone again. Before the chest opens there is no banner; on the tick the event arrives there is; it returns how many ticks the banner showed.</summary>
    static int StepThroughTheBanner(Rig rig, Entity chest)
    {
        int bannerTicks = 0;
        for (int i = 0; i < MaxTicksToKill; i++)
        {
            rig.Tick();
            if (!chest.IsOpened)
            {
                Assert.True(rig.Play.ChestBanner == ChestBanner.None, "the banner showed before the chest opened");
                continue;
            }
            if (rig.Play.ChestBanner == ChestBanner.None) return bannerTicks;
            bannerTicks++;
        }
        throw new Xunit.Sdk.XunitException("the banner did not go away in time");
    }

    [Fact]
    public void TheBannerShowsFromTheTickACommandedChestOpensForExactlyTheBannerLength()
    {
        var rig = MakeWithChestNearHero();
        var chest = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Chest);
        rig.Script.AddRange(PlayScriptParser.Parse("0,tap,chest"));
        rig.Play.BuildHitBoxes();

        int bannerTicks = StepThroughTheBanner(rig, chest);

        Assert.Equal(PlayController.ChestBannerTicks, bannerTicks);
    }

    [Fact]
    public void TheBannerShowsFromTheTickATappedChestOpensForExactlyTheBannerLength()
    {
        var rig = MakeWithChestNearHero();
        var chest = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Chest);
        rig.Play.BuildHitBoxes();
        var box = rig.Play.HitBoxes.Single();
        var centre = rig.View.ToPhysical(box.X + box.W / 2, box.Y + box.H / 2);
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, (int)centre.X, (int)centre.Y);

        int bannerTicks = StepThroughTheBanner(rig, chest);

        Assert.Equal(PlayController.ChestBannerTicks, bannerTicks);
    }

    [Fact]
    public void ASecondChestOpenedEventWhileTheBannerShowsRestartsItFromThatEventAndDoesNotAddToIt()
    {
        var rig = Make();
        var firstEntity = EntityId.From(_any.AnyCount(5));
        rig.Play.OnWorldEvent(new WorldEvent(rig.Session.World.TickCount, EventKind.ChestOpened, firstEntity, null, default, 0));
        int ticksBeforeSecond = _any.AnyCount(PlayController.ChestBannerTicks - 1);
        Step(rig, ticksBeforeSecond);
        rig.Play.OnWorldEvent(new WorldEvent(rig.Session.World.TickCount, EventKind.ChestOpened, EntityId.From(firstEntity.Value + 1), null, default, 0));

        int bannerTicksAfterSecond = 0;
        while (rig.Play.ChestBanner != ChestBanner.None && bannerTicksAfterSecond < 2 * PlayController.ChestBannerTicks)
        {
            bannerTicksAfterSecond++;
            rig.Tick();
        }

        Assert.Equal(PlayController.ChestBannerTicks, bannerTicksAfterSecond);
    }

    // ---- a hero without the fire staff ----

    static (int X, int Y) FireballButton(Rig rig)
    {
        var button = HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), rig.ViewSize.Width, rig.ViewSize.Height, TestDensity, rig.SafeBottom);
        return (button.CenterX, button.CenterY);
    }

    static void Press(Rig rig, (int X, int Y) at)
    {
        rig.Play.Press(PointerPhase.Down, at.X, at.Y);
        rig.Play.Press(PointerPhase.Up, at.X, at.Y);
        rig.Tick();
    }

    // Breaks if the button he cannot see still takes the press.
    [Fact]
    public void WithoutTheStaffThereIsNoFireballButtonToPress()
    {
        var rig = Make(swordOnly: true);

        Press(rig, FireballButton(rig));

        Assert.DoesNotContain(rig.Lines("CMD"), line => line.Contains(nameof(SelectWeapon), StringComparison.Ordinal));
    }

    [Fact]
    public void AScriptPressOnTheMissingFireballButtonThrowsNamingTheStepsTarget()
    {
        var rig = Make(swordOnly: true);
        rig.Script.AddRange(PlayScriptParser.Parse("0,tap,btn:fire"));

        var thrown = Assert.Throws<InputFormatException>(() => rig.Tick());

        Assert.Equal(PlayScriptParser.TargetProperty(0), thrown.Property);
    }

    // Breaks if the find is not said, or the button stays missing after it.
    [Fact]
    public void OpeningTheStaffChestSaysSoAndTheFireballButtonThenWorks()
    {
        var hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        var rig = Make(chests: [new Vec3(hero.X, 0f, hero.Z + ChestDistanceUnits)], heroAt: hero, swordOnly: true, staffChest: 0);
        var chest = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Chest);
        Assert.True(rig.Session.World.Submit(new OpenChest(chest.Id)).Accepted);
        for (int i = 0; i < MaxTicksToKill && !chest.IsOpened; i++) rig.Tick();

        Assert.Equal(ChestBanner.FireStaffFound, rig.Play.ChestBanner);
        Press(rig, FireballButton(rig));
        Assert.Equal(WeaponKind.Fireball, rig.Session.World.HeroControl.Weapon);
    }

    // Breaks if the find is not said, or a tap on an enemy does not then throw at it.
    [Fact]
    public void OpeningTheInstantCastChestSaysSoAndAFireballTapOnAnEnemyThenThrows()
    {
        var hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        var rig = Make(banshee: true, chests: [new Vec3(hero.X, 0f, hero.Z + ChestDistanceUnits)], heroAt: hero, staffChest: 0, gift: ChestContents.InstantCast);
        rig.Session.World.Immortal = true;
        var chest = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Chest);
        Assert.True(rig.Session.World.Submit(new OpenChest(chest.Id)).Accepted);
        for (int i = 0; i < MaxTicksToKill && !chest.IsOpened; i++) rig.Tick();
        Assert.Equal(ChestBanner.InstantCastFound, rig.Play.ChestBanner);

        Press(rig, FireballButton(rig));
        rig.Script.AddRange(PlayScriptParser.Parse($"{rig.Session.ShotClock},tap,banshee"));
        rig.Play.BuildHitBoxes();
        rig.Tick();
        rig.Tick();

        Assert.Contains(rig.Lines("CMD"), line => line.Contains(nameof(InstantCast), StringComparison.Ordinal) && line.EndsWith("ok", StringComparison.Ordinal));
    }

    // ---- touch ownership ----

    [Fact]
    public void AFingerThatVanishesWithoutAnUpBecomesACancel()
    {
        var rig = Make();
        int id = _any.AnyCount(9);
        var at = AnyPixel();
        rig.Play.Poll(new[] { Touch(id, PointerPhase.Down, at) }, mouseDown: false, 0, 0);

        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: false, 0, 0);

        Assert.Equal(new[] { PointerLine("Down", at), PointerLine("Cancel", at) }, PointerLinesWithoutView(rig));
    }

    [Fact]
    public void WhileATouchOwnsThePressTheMouseDoesNotStartASecondPress()
    {
        var rig = Make();
        int id = _any.AnyCount(9);
        rig.Play.Poll(new[] { Touch(id, PointerPhase.Down, AnyPixel()) }, mouseDown: true, 20, 20);
        rig.Play.Poll(new[] { Touch(id, PointerPhase.Move, AnyPixel()) }, mouseDown: true, 22, 22);

        Assert.Single(rig.Lines("PTR"));
    }

    [Fact]
    public void ATouchThatIsNotTheOwnerIsIgnored()
    {
        var rig = Make();
        int owner = _any.AnyCount(9);
        int other = owner + 1;
        var ownerAt = AnyPixel();
        rig.Play.Poll(new[] { Touch(owner, PointerPhase.Down, ownerAt) }, mouseDown: false, 0, 0);

        rig.Play.Poll(new[] { Touch(other, PointerPhase.Down, AnyPixel()), Touch(owner, PointerPhase.Up, ownerAt) }, mouseDown: false, 0, 0);

        Assert.Equal(new[] { PointerLine("Down", ownerAt), PointerLine("Up", ownerAt) }, PointerLinesWithoutView(rig));
    }

    [Fact]
    public void ACancelledTouchEndsThePressAndAnotherTouchMayStartOne()
    {
        var rig = Make();
        int first = _any.AnyCount(9);
        var firstAt = AnyPixel();
        var secondAt = AnyPixel();
        rig.Play.Poll(new[] { Touch(first, PointerPhase.Down, firstAt) }, mouseDown: false, 0, 0);
        rig.Play.Poll(new[] { Touch(first, PointerPhase.Cancel, firstAt) }, mouseDown: false, 0, 0);

        rig.Play.Poll(new[] { Touch(first + 1, PointerPhase.Down, secondAt) }, mouseDown: false, 0, 0);

        Assert.Equal(new[] { PointerLine("Down", firstAt), PointerLine("Cancel", firstAt), PointerLine("Down", secondAt) }, PointerLinesWithoutView(rig));
    }

    [Fact]
    public void TheMouseDrivesAPressWhenNoTouchIsDown()
    {
        var rig = Make();
        var downAt = AnyPixel();
        var upAt = AnyPixel();
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, downAt.X, downAt.Y);
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, upAt.X, upAt.Y);
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: false, upAt.X, upAt.Y);

        Assert.Equal(new[] { PointerLine("Down", downAt), PointerLine("Up", upAt) }, PointerLinesWithoutView(rig));
    }

    [Fact]
    public void ThePointerLineGivesTheViewAndTheDensity()
    {
        var rig = Make();
        var at = AnyPixel();
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, at.X, at.Y);

        Assert.Equal($"{PointerLine("Down", at)} view {rig.ViewSize.Width}x{rig.ViewSize.Height} density {TestDensity}", rig.Lines("PTR").Single());
    }

    [Fact]
    public void WithPointerLoggingOffNoPointerLineIsWritten()
    {
        var rig = Make(logPointer: false);
        var at = AnyPixel();
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, at.X, at.Y);

        Assert.Empty(rig.Lines("PTR"));
    }

    // ---- cancel ----

    [Fact]
    public void CancelPointerEndsAnAimWhenOnlyTheMouseIsDown()
    {
        var rig = Make();
        rig.Session.World.Submit(new SelectWeapon(WeaponKind.Fireball));
        var (x, y) = rig.Physical(new Vec3(rig.Session.World.Hero.Pos.X + 2, 0, rig.Session.World.Hero.Pos.Z));
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, x, y);
        Step(rig, PlayInput.HoldTicks + 1);
        Assert.True(rig.Play.Aiming);

        rig.Play.CancelPointer();
        rig.Tick();

        Assert.False(rig.Play.Aiming);
    }

    [Fact]
    public void CancelPointerLeavesAPressThatNeitherATouchNorTheMouseOwns()
    {
        var rig = Make();
        rig.Session.World.Submit(new SelectWeapon(WeaponKind.Fireball));
        var target = new Vec3(rig.Session.World.Hero.Pos.X + 2, 0, rig.Session.World.Hero.Pos.Z);
        rig.Script.AddRange(PlayScriptParser.Parse($"0,down,floor@{target.X.ToString(System.Globalization.CultureInfo.InvariantCulture)},{target.Z.ToString(System.Globalization.CultureInfo.InvariantCulture)}"));
        Step(rig, PlayInput.HoldTicks + 1);
        Assert.True(rig.Play.Aiming);

        rig.Play.CancelPointer();
        rig.Tick();

        Assert.True(rig.Play.Aiming);
    }

    // ---- play script ----

    [Fact]
    public void AScriptTapPressesNowAndReleasesOnTheNextTick()
    {
        var rig = Make();
        var target = rig.Session.World.Hero.Pos;
        rig.Script.AddRange(PlayScriptParser.Parse($"0,tap,floor@{Invariant(target.X + 1)},{Invariant(target.Z)}"));

        rig.Tick();
        Assert.Equal(new[] { "PTR Down" }, rig.Lines("PTR").Select(line => line[..line.IndexOf(" at", StringComparison.Ordinal)]));
        rig.Tick();

        Assert.Equal(new[] { "PTR Down", "PTR Up" }, rig.Lines("PTR").Select(line => line[..line.IndexOf(" at", StringComparison.Ordinal)]));
    }

    [Fact]
    public void ATapOnTheFloorMakesAMoveMarkWhereTheHeroWasSent()
    {
        var rig = Make();
        var hero = rig.Session.World.Hero.Pos;
        float targetX = hero.X + 2;
        rig.Script.AddRange(PlayScriptParser.Parse($"0,tap,floor@{Invariant(targetX)},{Invariant(hero.Z)}"));

        rig.Tick();

        Assert.Equal(targetX, rig.Play.MoveMark.X, MarkToleranceUnits);
        Assert.Equal(hero.Z, rig.Play.MoveMark.Z, MarkToleranceUnits);
        Assert.Equal(rig.Session.World.TickCount - 1, rig.Play.MoveMark.Tick); // set while the world was still on the tick before it stepped
    }

    [Fact]
    public void TwoScriptStepsOnOneTickRunInTheOrderTheyWereWritten()
    {
        var rig = Make();
        var hero = rig.Session.World.Hero.Pos;
        rig.Script.AddRange(PlayScriptParser.Parse($"0,tap,btn:fire;0,tap,floor@{Invariant(hero.X + 1)},{Invariant(hero.Z)}"));

        rig.Tick();

        var steps = rig.Lines("SCRIPT").Select(line => line.Split(' ')[3]).ToArray();
        Assert.Equal(new[] { "btn:fire", $"floor@{Invariant(hero.X + 1)},{Invariant(hero.Z)}" }, steps);
    }

    [Fact]
    public void AScriptStepAfterARestartOnTheSameTickActsOnTheNewWorld()
    {
        var rig = Make(banshee: true);
        StepUntilHeroDead(rig);
        Step(rig, GameConfig.TickRate);
        int clock = rig.Session.ShotClock;
        var oldWorld = rig.Session.World;
        var spot = oldWorld.Hero.Pos;
        rig.Script.AddRange(PlayScriptParser.Parse($"{clock},tap,floor@{Invariant(spot.X)},{Invariant(spot.Z)};{clock},down,floor@{Invariant(spot.X)},{Invariant(spot.Z + 1)}"));

        rig.Tick();

        Assert.Equal(1, rig.Restarts);
        Assert.NotSame(oldWorld, rig.Session.World);
        Assert.Equal(CommandOrder.Move, rig.Session.World.HeroControl.Order);
        Assert.Equal(CommandOrder.None, oldWorld.HeroControl.Order);
    }

    [Fact]
    public void AScriptTargetThatCannotBeFoundThrowsNamingTheStepsTarget()
    {
        var rig = Make();
        int stepIndex = 1;
        rig.Script.AddRange(PlayScriptParser.Parse("5,tap,btn:fire;0,tap,banshee"));

        var thrown = Assert.Throws<InputFormatException>(() => rig.Tick());

        Assert.Equal(PlayScriptParser.TargetProperty(stepIndex), thrown.Property);
    }

    [Fact]
    public void ARepeatTargetWithNoEarlierStepThrowsNamingTheStepsTarget()
    {
        var rig = Make();
        rig.Script.AddRange(PlayScriptParser.Parse("0,up"));

        var thrown = Assert.Throws<InputFormatException>(() => rig.Tick());

        Assert.Equal(PlayScriptParser.TargetProperty(0), thrown.Property);
    }

    [Fact]
    public void ABansheeScriptTargetIsTappedWhereShesDrawn()
    {
        var rig = Make(banshee: true);
        var banshee = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Banshee);
        rig.Script.AddRange(PlayScriptParser.Parse("0,tap,banshee"));
        rig.Play.BuildHitBoxes();

        rig.Tick();

        Assert.Equal(banshee.Id, rig.Session.World.HeroControl.OrderTargetId);
    }

    // Breaks if a tap casts, or walks to the floor under the finger, which is behind her, instead of to where she stands.
    // Breaks if the tap is turned into a walk to a tile he cannot enter, which Core refuses, so nothing happens.
    [Fact]
    public void WithTheFireballATapOnAnEnemyOverLavaThrowsAtIt()
    {
        var rig = Make(shadeOverLava: true);
        rig.Session.World.Immortal = true;
        rig.Session.World.Submit(new SelectWeapon(WeaponKind.Fireball));
        rig.Play.BuildHitBoxes();
        var box = rig.Play.HitBoxes.Single();
        var centre = rig.View.ToPhysical(box.X + box.W / 2, box.Y + box.H / 2);

        Press(rig, ((int)centre.X, (int)centre.Y));

        // Its own throws fill World.Fireballs, so look at what the hero is doing.
        Assert.True(rig.Session.World.HeroControl.IsCasting);
    }

    [Fact]
    public void WithTheFireballATapOnABansheeWalksToHer()
    {
        var rig = Make(banshee: true);
        var banshee = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Banshee);
        var stood = banshee.Pos;
        rig.Script.AddRange(PlayScriptParser.Parse("0,tap,btn:fire;1,tap,banshee"));
        rig.Play.BuildHitBoxes();

        const int scriptTicks = 3; // the two script steps, and one for the walk order to be taken
        const float markSlackUnits = 0.2f; // she floats a little way in those ticks
        for (int i = 0; i < scriptTicks; i++) rig.Tick();

        Assert.False(rig.Session.World.HeroControl.IsCasting);
        Assert.Empty(rig.Session.World.Fireballs);
        Assert.Equal(stood.X, rig.Play.MoveMark.X, markSlackUnits);
        Assert.Equal(stood.Z, rig.Play.MoveMark.Z, markSlackUnits);
    }

    [Fact]
    public void AChestScriptTargetOpensTheChest()
    {
        var rig = Make(chests: [new Vec3(TestWorlds.RoomSize / 2 + 0.5f, 0f, TestWorlds.RoomSize / 2 + 0.5f)], heroAt: new Vec3(TestWorlds.RoomSize / 2 - 2.5f, 0f, TestWorlds.RoomSize / 2 + 0.5f));
        rig.Script.AddRange(PlayScriptParser.Parse("0,tap,chest"));
        rig.Play.BuildHitBoxes();

        var chest = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Chest);

        for (int i = 0; i < MaxTicksToKill && !chest.IsOpened; i++) rig.Tick();

        Assert.True(chest.IsOpened);
        Assert.Single(rig.Lines("CMD"), line => line.Contains(nameof(OpenChest), StringComparison.Ordinal));
    }

    // ---- several chests ----

    Rig MakeWithTwoChests()
    {
        const float middle = TestWorlds.RoomSize / 2 + 0.5f;
        var rig = Make(chests: [new Vec3(middle + ChestDistanceUnits, 0f, middle), new Vec3(middle - ChestDistanceUnits, 0f, middle)], heroAt: new Vec3(middle, 0f, middle));
        rig.Camera.Place(middle, middle, false);
        return rig;
    }

    static Entity[] ChestsOf(Rig rig) => rig.Session.World.Entities.Where(entity => entity.Kind == EntityKind.Chest).ToArray();

    static void StepUntilOpen(Rig rig, Entity chest)
    {
        for (int i = 0; i < MaxTicksToKill && !chest.IsOpened; i++) rig.Tick();
    }

    [Fact]
    public void ATapOnTheSecondChestOpensThatOneOnly()
    {
        var rig = MakeWithTwoChests();
        var second = ChestsOf(rig)[1];
        rig.Play.BuildHitBoxes();
        var box = rig.Play.HitBoxes.Single(hitBox => hitBox.Id == second.Id);
        var centre = rig.View.ToPhysical(box.X + box.W / 2, box.Y + box.H / 2);

        Press(rig, (int)centre.X, (int)centre.Y);
        StepUntilOpen(rig, second);

        Assert.Equal(new[] { second }, ChestsOf(rig).Where(chest => chest.IsOpened));
    }

    [Fact]
    public void AChestScriptTargetGoesToTheNextClosedChest()
    {
        var rig = MakeWithTwoChests();
        rig.Script.AddRange(PlayScriptParser.Parse($"0,tap,chest;{SecondTapTick},tap,chest"));
        rig.Play.BuildHitBoxes();

        StepUntilOpen(rig, ChestsOf(rig)[0]);
        rig.Play.BuildHitBoxes();
        Step(rig, SecondTapTick);
        StepUntilOpen(rig, ChestsOf(rig)[1]);

        Assert.All(ChestsOf(rig), chest => Assert.True(chest.IsOpened));
    }

    [Fact]
    public void AnOpenedChestLosesItsHitBoxAndTheOthersKeepTheirs()
    {
        var rig = MakeWithTwoChests();
        var (first, second) = (ChestsOf(rig)[0], ChestsOf(rig)[1]);
        rig.Session.World.Submit(new OpenChest(first.Id));
        StepUntilOpen(rig, first);

        rig.Play.BuildHitBoxes();

        Assert.Equal(second.Id, Assert.Single(rig.Play.HitBoxes).Id);
    }

    // ---- hit boxes and picking ----

    [Fact]
    public void HitBoxesCoverTheLivingBansheeAndTheClosedChest()
    {
        var rig = Make(banshee: true, chests: [new Vec3(_any.AnyCount(3) + 0.5f, 0f, _any.AnyCount(3) + 0.5f)]);

        rig.Play.BuildHitBoxes();

        Assert.Equal(new[] { PickKind.Enemy, PickKind.Chest }, rig.Play.HitBoxes.Select(box => box.Kind).OrderBy(kind => kind));
    }

    [Fact]
    public void HitBoxesAreRebuiltNotAppended()
    {
        var rig = Make(banshee: true);
        rig.Play.BuildHitBoxes();
        rig.Play.BuildHitBoxes();

        Assert.Single(rig.Play.HitBoxes);
    }

    [Fact]
    public void ATapOnABansheeAttacksHer()
    {
        var rig = Make(banshee: true);
        var banshee = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Banshee);
        rig.Play.BuildHitBoxes();
        var box = rig.Play.HitBoxes.Single();
        var centre = rig.View.ToPhysical(box.X + box.W / 2, box.Y + box.H / 2);

        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, (int)centre.X, (int)centre.Y);
        rig.Tick();

        Assert.Equal(banshee.Id, rig.Session.World.HeroControl.OrderTargetId);
        Assert.Equal(CommandOrder.Attack, rig.Session.World.HeroControl.Order);
    }

    // ---- commands log ----

    [Fact]
    public void ACommandLineIsWrittenForEachCommandWhenCommandLoggingIsOn()
    {
        var rig = Make();
        var hero = rig.Session.World.Hero.Pos;
        rig.Script.AddRange(PlayScriptParser.Parse($"0,tap,floor@{Invariant(hero.X + 1)},{Invariant(hero.Z)}"));

        rig.Tick();

        Assert.Single(rig.Lines("CMD"));
    }

    [Fact]
    public void WithCommandLoggingOffNoCommandLineIsWritten()
    {
        var rig = Make(logCommands: false);
        var hero = rig.Session.World.Hero.Pos;
        rig.Script.AddRange(PlayScriptParser.Parse($"0,tap,floor@{Invariant(hero.X + 1)},{Invariant(hero.Z)}"));

        rig.Tick();

        Assert.Empty(rig.Lines("CMD"));
    }

    // ---- insets (Android rule) ----

    /// <summary>Presses and releases the mouse at a point and runs the tick that handles it.</summary>
    static void Press(Rig rig, int x, int y)
    {
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: true, x, y);
        rig.Tick();
        rig.Play.Poll(Array.Empty<PointerState>(), mouseDown: false, x, y);
        rig.Tick();
    }

    PxRect FireButton(Rig rig)
    {
        var (width, height) = rig.ViewSize;
        return HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), width, height, TestDensity, rig.SafeBottom);
    }

    [Fact]
    public void TheButtonHitTestFollowsTheInsetAfterAPressWithTheOldOne()
    {
        var rig = Make();
        var before = FireButton(rig);
        Press(rig, before.CenterX, before.CenterY);
        Assert.Equal(WeaponKind.Fireball, rig.Session.World.HeroControl.Weapon);
        rig.Session.World.Submit(new SelectWeapon(WeaponKind.Melee));
        rig.SafeBottom = InsetShiftPx;
        var after = FireButton(rig);
        Assert.False(after.Contains(before.CenterX, before.CenterY), "the test inset must move the button off its old centre");

        Press(rig, after.CenterX, after.CenterY);

        Assert.Equal(WeaponKind.Fireball, rig.Session.World.HeroControl.Weapon);
    }

    [Fact]
    public void AButtonPressedWhereItWasBeforeTheInsetChangedIsNotAHitAfterAPressThatWas()
    {
        var rig = Make();
        var before = FireButton(rig);
        Press(rig, before.CenterX, before.CenterY);
        Assert.Equal(WeaponKind.Fireball, rig.Session.World.HeroControl.Weapon);
        rig.Session.World.Submit(new SelectWeapon(WeaponKind.Melee));
        rig.SafeBottom = InsetShiftPx;
        Assert.False(FireButton(rig).Contains(before.CenterX, before.CenterY), "the test inset must move the button off its old centre");

        Press(rig, before.CenterX, before.CenterY);

        Assert.NotEqual(WeaponKind.Fireball, rig.Session.World.HeroControl.Weapon);
    }

    [Fact]
    public void AScriptButtonTargetUsesTheInsetAtTheTimeOfTheStep()
    {
        var rig = Make();
        rig.Script.AddRange(PlayScriptParser.Parse("0,tap,btn:fire;1,tap,btn:fire"));
        rig.Tick();
        rig.SafeBottom = InsetShiftPx;
        rig.Tick();

        var targets = rig.Lines("SCRIPT").Select(line => line[(line.IndexOf("screen", StringComparison.Ordinal) + "screen ".Length)..]).ToArray();
        Assert.NotEqual(targets[0], targets[1]);
    }

    // ---- the torch ----

    // Breaks if a press on the torch button does not reach the world.
    [Fact]
    public void APressOnTheTorchButtonLightsTheTorch()
    {
        var rig = Make();
        var (width, height) = rig.ViewSize;
        var button = HudLayout.TorchButtonRect(width, height, TestDensity, rig.SafeBottom);

        Press(rig, button.CenterX, button.CenterY);

        Assert.True(rig.Session.World.Hero.Loadout.TorchLit);
    }

    // Breaks if the key does nothing, or goes on toggling every tick after one press.
    [Fact]
    public void TheTorchKeyTogglesTheTorchOnce()
    {
        var rig = Make();

        rig.Play.PressTorchKey();
        Step(rig, 2);

        Assert.True(rig.Session.World.Hero.Loadout.TorchLit);
    }

    // Breaks if a key pressed just before a restart lights the torch of the new game.
    [Fact]
    public void RestartingForgetsAPressedTorchKey()
    {
        var rig = Make();
        rig.Play.PressTorchKey();

        rig.Session.Restart();
        rig.Play.ResetAfterRestart();
        rig.Tick();

        Assert.False(rig.Session.World.Hero.Loadout.TorchLit);
    }

    // Breaks if the script's torch target is not where the button is.
    [Fact]
    public void AScriptTapOnTheTorchButtonLightsTheTorch()
    {
        var rig = Make();
        rig.Script.AddRange(PlayScriptParser.Parse("0,tap,btn:torch"));

        Step(rig, 2);

        Assert.True(rig.Session.World.Hero.Loadout.TorchLit);
    }

    static string Invariant(float value) => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
}
