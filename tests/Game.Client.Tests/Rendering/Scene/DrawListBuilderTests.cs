using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Core.Maps;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Cameras;
using Game.Client.Maps;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Overlay;
using Game.Client.Rendering.Scene;
using Game.Client.Rendering.Sprites;

namespace Game.Client.Tests.Rendering.Scene;

public class DrawListBuilderTests
{
    // The test view is a few tiles wide, so a far tile is off the target.
    const float TestPpu = 14f;
    const int ViewWidth = 120;
    const int ViewHeight = 90;
    const int ViewScale = 4;
    const int ViewMargin = 1;

    // Frame sizes of the fake sprites, in px: a wall is tall enough to hide a character behind it.
    const string FloorSheet = "floor";
    const string WallSheet = "wall";
    const string TorchSheet = "torch";
    const string ChestLiftedSheet = "chest-lifted", ChestOpenSheet = "chest-open";
    const string ChestClosedSheet = "chest-closed";
    const string CharacterSheet = "character";
    const string PotionSheet = "potion";
    const int FloorW = 28, FloorH = 14;
    const int WallW = 28, WallH = 60;
    const int TorchW = 8, TorchH = 16;
    const int ChestW = 14, ChestH = 12;
    const int CharacterW = 14, CharacterH = 28;
    const float CharacterScale = 2.5f;
    const int FloorVariantCount = 6;
    const int OneDirectionToTheRight = 1;
    const float Alpha0 = 0f, Alpha1 = 1f;
    const int MaxTicksToOpen = 300; // an adjacent chest opens well inside this
    const int MaxTicksToKill = 300; // an adjacent banshee dies well inside this

    // The rig's level allows these, so the builder knows their slots.
    static readonly LevelLooks _looks = LevelLooks.For([EntityKind.Banshee, EntityKind.HollowWarden, EntityKind.CinderShade, EntityKind.GnashingCoffer, EntityKind.EmberWisp], "test", "test");
    static readonly int _bansheeSlot = _looks.SlotOf(EntityKind.Banshee);

    readonly AnyInput _any;

    public DrawListBuilderTests(ITestOutputHelper output) => _any = new AnyInput(output);

    sealed class FakeSprites : ISpriteSource<string>
    {
        public int FloorVariants { get; init; } = FloorVariantCount;
        public List<int> FloorRequests { get; } = new();
        public List<int> TorchDirections { get; } = new();
        public List<float> CharacterTicks { get; } = new();

        public SpriteFrame<string> Floor(int variant)
        {
            FloorRequests.Add(variant);
            return new(FloorSheet, new PxRect(variant * FloorW, 0, FloorW, FloorH), FloorW / 2, FloorH / 2, 1f);
        }

        public SpriteFrame<string> Terrain(TerrainStyle style, int variant) => new(style.ToString(), new PxRect(variant * FloorW, 0, FloorW, FloorH), FloorW / 2, FloorH / 2, 1f);

        public SpriteFrame<string> Wall(float heightUnits) => new(WallSheet, new PxRect(0, 0, WallW, WallH), WallW / 2, WallH - 1, heightUnits);

        public SpriteFrame<string> TorchFacing(int direction)
        {
            TorchDirections.Add(direction);
            return new(TorchSheet, new PxRect(0, direction * TorchH, TorchW, TorchH), TorchW / 2, TorchH - 1, 1f);
        }

        public SpriteFrame<string> Chest(ChestLid lid) => new(lid switch { ChestLid.Open => ChestOpenSheet, ChestLid.Lifted => ChestLiftedSheet, _ => ChestClosedSheet }, new PxRect(0, 0, ChestW, ChestH), ChestW / 2, ChestH - 1, 1f);

        public SpriteFrame<string> Pickup(PickupKind kind) => new(PotionSheet, new PxRect(0, 0, ChestW, ChestH), ChestW / 2, ChestH - 1, 1f);

        public SpriteFrame<string> Character(Entity entity, float fractionalTick)
        {
            CharacterTicks.Add(fractionalTick);
            return new(CharacterSheet, new PxRect(0, 0, CharacterW, CharacterH), CharacterW / 2, CharacterH - 1, CharacterScale);
        }
    }

    sealed class Rig
    {
        public FakeSprites Sprites = new();
        public WorldSession Session = null!;
        public Camera Camera = null!;
        public DrawListBuilder<string> Builder = null!;
        public List<(float X, float Z)> DirectionArguments = new();
    }

    Rig Make(string[] rows, Vec3 hero, IEnumerable<Vec3>? banshees = null, IEnumerable<Vec3>? chests = null, IReadOnlyList<Torch>? torches = null, int torchOffset = 0, int directionResult = 0, bool smooth = false, FakeSprites? sprites = null, IEnumerable<EnemyPlacement>? enemies = null, Balance? balance = null)
    {
        var rig = new Rig();
        if (sprites != null) rig.Sprites = sprites;
        ulong seed = _any.AnyWorldSeed();
        rig.Session = new WorldSession(() => new World(new WorldSetup(TileMap.FromRows(rows), seed, hero, (banshees ?? []).Select(p => new EnemyPlacement(EntityKind.Banshee, p)).Concat(enemies ?? []).ToList(), chests?.ToList() ?? new List<Vec3>(), balance ?? TestBalance.Shipped)), smooth, _ => { }, null);
        rig.Camera = new Camera();
        rig.Camera.Configure(TestPpu, ViewWidth, ViewHeight, ViewScale, ViewMargin);
        rig.Camera.Place(hero.X, hero.Z, false);
        rig.Builder = new DrawListBuilder<string>(rig.Sprites, (x, z) =>
        {
            rig.DirectionArguments.Add((x, z));
            return directionResult;
        }, rig.Camera, rig.Session, torches ?? Array.Empty<Torch>(), torchOffset, _looks);
        return rig;
    }

    static string[] OpenRows(int size) => Enumerable.Range(0, size).Select(_ => new string('.', size)).ToArray();

    /// <summary>An open room with one wall tile set to <paramref name="wall"/> at (x, z).</summary>
    static string[] RowsWithWalls(int size, params (int X, int Z)[] walls)
    {
        var rows = OpenRows(size).Select(row => row.ToCharArray()).ToArray();
        foreach (var (x, z) in walls) rows[z][x] = 'm';
        return rows.Select(row => new string(row)).ToArray();
    }

    // ---- terrain ----

    // Breaks if a blocked tile is drawn as plain floor, or plain floor is marked to glow.
    [Fact]
    public void A_styled_tile_is_drawn_with_its_style_and_marked_self_lit_and_the_others_are_not()
    {
        var hero = new Vec3(1.5f, 0f, 1.5f);
        var rig = Make(["....", ".~..", "...."], hero);
        var terrain = new LevelTerrain(rig.Session.World.Map, [new StyledTile(1, 1, "lava", "terrain.data[5]")]);
        var builder = new DrawListBuilder<string>(rig.Sprites, (_, _) => 0, rig.Camera, rig.Session, Array.Empty<Torch>(), 0, _looks, terrain);

        builder.Build(0f, Alpha0);

        var glowing = Assert.Single(builder.FloorItems, item => item.SelfLit);
        Assert.Equal(TerrainStyle.Lava.ToString(), glowing.Frame.Sheet);
        Assert.All(builder.FloorItems.Where(item => !item.SelfLit), item => Assert.Equal(FloorSheet, item.Frame.Sheet));
    }

    // ---- order ----

    [Fact]
    public void StandingItemsAreSortedByKeyBackToFront()
    {
        var hero = new Vec3(5.5f, 0f, 5.5f);
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (4, 4), (7, 6), (6, 7)), hero, banshees: new[] { new Vec3(3.5f, 0f, 3.5f), new Vec3(7.5f, 0f, 7.5f) });

        rig.Builder.Build(0f, Alpha0);

        var keys = rig.Builder.StandingItems.Select(item => item.Key).ToList();
        Assert.Equal(keys.OrderBy(key => key), keys);
        Assert.True(keys.Count >= 5);
    }

    [Fact]
    public void ItemsWithTheSameKeyKeepTheirCreationOrder()
    {
        var spot = new Vec3(6.5f, 0f, 6.5f);
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(4.5f, 0f, 4.5f), banshees: new[] { spot }, chests: [spot]);

        rig.Builder.Build(0f, Alpha0);

        // The chest is created before the banshee (entity order), and both have the same key.
        var sameKey = rig.Builder.StandingItems.Where(item => item.Frame.Sheet == ChestClosedSheet || item.LookSlot == _bansheeSlot).ToList();
        Assert.Equal(sameKey[0].Key, sameKey[1].Key);
        Assert.Equal(new[] { ChestClosedSheet, CharacterSheet }, sameKey.Select(item => item.Frame.Sheet));
        Assert.True(sameKey[0].Sequence < sameKey[1].Sequence);
    }

    [Fact]
    public void AnItemCreatedLaterWithASmallerKeySortsFirst()
    {
        var hero = new Vec3(8.5f, 0f, 8.5f);
        var rig = Make(OpenRows(TestWorlds.RoomSize), hero, banshees: new[] { new Vec3(2.5f, 0f, 2.5f) }, chests: [new Vec3(6.5f, 0f, 6.5f)]);

        rig.Builder.Build(0f, Alpha0);

        Assert.Equal(new[] { CharacterSheet, ChestClosedSheet, CharacterSheet }, rig.Builder.StandingItems.Select(item => item.Frame.Sheet));
        Assert.Equal(_bansheeSlot, rig.Builder.StandingItems[0].LookSlot);
    }

    // ---- wall fade ----

    // A staff that reaches no tile's centre from a hero who stands off one, so that only the fade round him is left.
    const float TinyReach = 0.01f;
    static readonly Vec3 _offCentre = new(6.2f, 0f, 6.2f);

    static Balance ShortReach => Balance.Parse(System.Text.RegularExpressions.Regex.Replace(TestBalance.Text, @"fire_staff\.range\s*=\s*[\d.]+", FormattableString.Invariant($"fire_staff.range = {TinyReach}")));

    // Breaks if a wall that hides something is not drawn faded all over.
    [Fact]
    public void AWallThatHidesFloorInReachIsSeenThroughAndNotHoledRoundTheHero()
    {
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (7, 7)), new Vec3(6.5f, 0f, 6.5f));

        rig.Builder.Build(0f, Alpha0);

        var wall = rig.Builder.StandingItems.Single(item => item.IsWall);
        Assert.True(wall.IsSeeThrough);
        Assert.False(wall.IsFaded);
    }

    // Breaks if nothing is drawn under a faded wall: its gaps then show black.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ThereIsFloorUnderAWallOnlyWhenItIsSeenThrough(bool hidesSomething)
    {
        var rows = RowsWithWalls(TestWorlds.RoomSize, (7, 7));
        var rig = hidesSomething ? Make(rows, new Vec3(6.5f, 0f, 6.5f)) : Make(rows, _offCentre, balance: ShortReach);

        rig.Builder.Build(0f, Alpha0);

        var under = rig.Camera.ProjI(7.5f, 0f, 7.5f);
        var there = rig.Builder.FloorItems.Where(item => item.TopLeft == (under.X - item.Frame.AnchorX, under.Y - item.Frame.AnchorY)).ToList();
        Assert.Equal(hidesSomething, there.Count == 1);
        Assert.All(there, item => Assert.True(item.IsUnderWall));
    }

    // Breaks if a tap does not pass the wall holed round the hero.
    [Fact]
    public void ATapPassesTheWallHoledRoundTheHero()
    {
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (8, 7)), _offCentre, balance: ShortReach);

        rig.Builder.Build(0f, Alpha0);

        Assert.True(rig.Builder.StandingItems.Single(item => item.IsWall).IsFaded);
        Assert.True(rig.Builder.SeeThrough.Contains(8, 7));
    }

    [Fact]
    public void AWallBehindTheHeroIsNotFadedEvenWhenItOverlapsHim()
    {
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (5, 5)), new Vec3(6.5f, 0f, 6.5f), balance: ShortReach);

        rig.Builder.Build(0f, Alpha0);

        var wall = rig.Builder.StandingItems.Single(item => item.IsWall);
        Assert.True(wall.Rect.Intersects(HeroRect(rig.Builder)), "the wall must overlap the hero for this test to mean anything");
        Assert.False(wall.IsFaded);
    }

    [Fact]
    public void AWallInFrontOfTheHeroThatOverlapsHimIsFadedAroundHim()
    {
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (8, 7)), _offCentre, balance: ShortReach);

        rig.Builder.Build(0f, Alpha0);

        var wall = rig.Builder.StandingItems.Single(item => item.IsWall);
        Assert.True(wall.IsFaded);
        Assert.True(wall.FadeRadius > 0f);
        var hero = HeroRect(rig.Builder);
        Assert.InRange(wall.FadeCentre.X, hero.X, hero.Right);
        Assert.InRange(wall.FadeCentre.Y, hero.Y, hero.Bottom);
    }

    [Fact]
    public void AWallInFrontOfTheHeroThatDoesNotOverlapHimIsNotFaded()
    {
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (11, 3)), new Vec3(3.5f, 0f, 6.5f));

        rig.Builder.Build(0f, Alpha0);

        var walls = rig.Builder.StandingItems.Where(item => item.IsWall).ToList();
        Assert.All(walls, wall => Assert.False(wall.Rect.Intersects(HeroRect(rig.Builder))));
        Assert.All(walls, wall => Assert.False(wall.IsFaded));
    }

    /// <summary>The hero's own sprite rectangle, which lies inside the fade box the builder uses.</summary>
    static PxRect HeroRect(DrawListBuilder<string> builder) => builder.StandingItems.Single(item => item.IsCharacter && item.LookSlot != _bansheeSlot).Rect;

    // ---- culling ----

    [Fact]
    public void WallsOffTheTargetAreCulledButTheFloorAndWallsInViewAreKept()
    {
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (12, 12), (3, 3)), new Vec3(2.5f, 0f, 2.5f));

        rig.Builder.Build(0f, Alpha0);

        var walls = rig.Builder.StandingItems.Where(item => item.IsWall).ToList();
        Assert.Single(walls);
        Assert.True(rig.Builder.FloorItems.Count > 0);
        Assert.True(rig.Builder.FloorItems.Count < TestWorlds.RoomSize * TestWorlds.RoomSize - 1, "far floor tiles must be culled");
    }

    [Fact]
    public void ACharacterFarOffTheTargetIsStillInTheList()
    {
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(2.5f, 0f, 2.5f), banshees: new[] { new Vec3(12.5f, 0f, 12.5f) });

        rig.Builder.Build(0f, Alpha0);

        var banshee = rig.Builder.StandingItems.Single(item => item.LookSlot == _bansheeSlot);
        Assert.True(banshee.Rect.Y >= ViewHeight + 2 * ViewMargin, "the banshee must be off the target for this test to mean anything");
    }

    // ---- leaving one out ----

    [Fact]
    public void AnOmittedCharacterIsTheOnlyThingTakenOutOfTheFrame()
    {
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(6.5f, 0f, 6.5f), banshees: new[] { new Vec3(4.5f, 0f, 4.5f) }, chests: [new Vec3(5.5f, 0f, 5.5f)]);
        rig.Builder.Build(0f, Alpha0);
        var before = rig.Builder.StandingItems.ToList();
        var banshee = before.Single(item => item.LookSlot == _bansheeSlot);

        rig.Builder.Omit(banshee.EntityId);

        Assert.Equal(before.Where(item => item != banshee), rig.Builder.StandingItems);
    }

    [Fact]
    public void OmittingTheWallsLeavesEverythingElse()
    {
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (7, 7)), new Vec3(6.5f, 0f, 6.5f), banshees: new[] { new Vec3(4.5f, 0f, 4.5f) });
        rig.Builder.Build(0f, Alpha0);
        var before = rig.Builder.StandingItems.ToList();

        rig.Builder.OmitWalls();

        Assert.Equal(before.Where(item => !item.IsWall), rig.Builder.StandingItems);
    }

    // ---- corpses ----

    /// <summary>A room where the hero has just killed the banshee beside him with his sword.</summary>
    Rig WithADeadBanshee()
    {
        var hero = new Vec3(6.5f, 0f, 6.5f);
        var rig = Make(OpenRows(TestWorlds.RoomSize), hero, banshees: new[] { new Vec3(7.3f, 0f, 6.5f) });
        var banshee = rig.Session.World.Entities.Single(entity => entity.IsEnemy);
        rig.Session.World.Submit(new Attack(banshee.Id));
        for (int tick = 0; tick < MaxTicksToKill && banshee.IsAlive; tick++) rig.Session.World.Tick();
        Assert.False(banshee.IsAlive);
        return rig;
    }

    static int DeathTick(Rig rig) => rig.Session.World.Entities.Single(entity => entity.IsEnemy).LastHitTick;

    static DrawItem<string>[] BansheeItems(Rig rig) => rig.Builder.StandingItems.Where(item => item.LookSlot == _bansheeSlot).ToArray();

    // Breaks if a body fades as soon as it falls, or not at all.
    [Fact]
    public void ADeadEnemyLingersWholeThenFades()
    {
        var rig = WithADeadBanshee();
        var corpse = TestBalance.Shipped.Corpse;
        int death = DeathTick(rig);

        rig.Builder.Build(death + corpse.LingerTicks, Alpha0);
        Assert.Equal(CorpseFade.Whole, BansheeItems(rig).Single().Dissolved);

        rig.Builder.Build(death + corpse.LingerTicks + corpse.FadeTicks / 2f, Alpha0);
        Assert.InRange(BansheeItems(rig).Single().Dissolved, 0.4f, 0.6f);
    }

    // Breaks if a faded body stays in the list: it is still drawn, or still found by whatever asks what is on screen.
    [Fact]
    public void ADeadEnemyIsGoneOnceItsFadeIsOver()
    {
        var rig = WithADeadBanshee();
        var corpse = TestBalance.Shipped.Corpse;

        rig.Builder.Build(DeathTick(rig) + corpse.LingerTicks + corpse.FadeTicks, Alpha0);

        Assert.Empty(BansheeItems(rig));
    }

    // Breaks if the fade takes chests or the living too: a chest has never been hit, so its "death" would be long ago.
    [Fact]
    public void ChestsAndTheLivingNeverFade()
    {
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(6.5f, 0f, 6.5f), banshees: new[] { new Vec3(2.5f, 0f, 2.5f) }, chests: [new Vec3(5.5f, 0f, 5.5f)]);

        rig.Builder.Build(TestBalance.Shipped.Corpse.LingerTicks + 10 * TestBalance.Shipped.Corpse.FadeTicks, Alpha0);

        Assert.Equal(3, rig.Builder.StandingItems.Count(item => item.Dissolved == CorpseFade.Whole));
    }

    // ---- floor ----

    [Fact]
    public void TheFloorVariantFormulaUsesEveryVariantOverTheMap()
    {
        var sprites = new FakeSprites();
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(7f, 0f, 7f), sprites: sprites);
        rig.Camera.Configure(TestPpu, ViewWidth * ViewScale * ViewScale, ViewHeight * ViewScale * ViewScale, ViewScale, ViewMargin);
        rig.Camera.Place(7f, 7f, false);

        rig.Builder.Build(0f, Alpha0);

        Assert.Equal(Enumerable.Range(0, FloorVariantCount), sprites.FloorRequests.Distinct().OrderBy(variant => variant));
        Assert.All(sprites.FloorRequests, variant => Assert.InRange(variant, 0, FloorVariantCount - 1));
    }

    // ---- torches ----

    [Fact]
    public void ATorchDirectionIsTheMapDirectionPlusTheOffsetWrappedByTheMask()
    {
        int directionCount = DrawListBuilder<string>.DirectionMask + 1;
        int result = directionCount - 1;
        int offset = _any.AnyCount(directionCount - 1);
        var torch = new Torch(6, 6, OneDirectionToTheRight, 0f);
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (6, 6)), new Vec3(6.5f, 0f, 8.5f), torches: new[] { torch }, torchOffset: offset, directionResult: result);

        rig.Builder.Build(0f, Alpha0);

        Assert.Equal((result + offset) % directionCount, rig.Sprites.TorchDirections.Single());
        Assert.Equal((torch.FaceDirX, torch.FaceDirZ), rig.DirectionArguments.Single());
    }

    [Fact]
    public void ATorchSortsInFrontOfACharacterStandingAtItsMountPoint()
    {
        var torch = new Torch(6, 6, 0f, OneDirectionToTheRight);
        var (mountX, mountZ) = torch.MountPoint;
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (6, 6)), new Vec3(mountX, 0f, mountZ), torches: new[] { torch });

        rig.Builder.Build(0f, Alpha0);

        var items = rig.Builder.StandingItems.Where(item => !item.IsWall).ToList();
        Assert.Equal(new[] { CharacterSheet, TorchSheet }, items.Select(item => item.Frame.Sheet));
    }

    // ---- entities ----

    [Fact]
    public void AClosedChestUsesTheClosedChestFrame()
    {
        var closed = Make(OpenRows(TestWorlds.RoomSize), new Vec3(4.5f, 0f, 4.5f), chests: [new Vec3(6.5f, 0f, 6.5f)]);
        closed.Builder.Build(0f, Alpha0);

        Assert.Contains(closed.Builder.StandingItems, item => item.Frame.Sheet == ChestClosedSheet);
        Assert.DoesNotContain(closed.Builder.StandingItems, item => item.Frame.Sheet == ChestOpenSheet);
    }

    [Fact]
    public void ACharacterIsAskedForItsFrameAtTheGivenFractionalTick()
    {
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(4.5f, 0f, 4.5f), banshees: new[] { new Vec3(6.5f, 0f, 6.5f) });
        float fractionalTick = _any.AnyFloat();

        rig.Builder.Build(fractionalTick, Alpha0);

        Assert.Equal(new[] { fractionalTick, fractionalTick }, rig.Sprites.CharacterTicks);
    }

    [Fact]
    public void ABansheeIsMarkedAsABansheeAndLiftedByItsHeight()
    {
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(4.5f, 0f, 4.5f), banshees: new[] { new Vec3(6.5f, 0f, 6.5f) });

        rig.Builder.Build(0f, Alpha0);

        var banshee = rig.Builder.StandingItems.Single(item => item.LookSlot == _bansheeSlot);
        Assert.True(banshee.IsCharacter);
        Assert.Equal(rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Banshee).Pos.Y, banshee.Lift);
    }

    [Fact]
    public void TheHeroIsMarkedAsACharacterButNotAsABansheeAndNotLifted()
    {
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(4.5f, 0f, 4.5f), banshees: new[] { new Vec3(6.5f, 0f, 6.5f) });

        rig.Builder.Build(0f, Alpha0);

        var hero = rig.Builder.StandingItems.Single(item => item.IsCharacter && item.LookSlot != _bansheeSlot);
        Assert.Equal(rig.Session.World.Hero.Pos.Y, hero.Lift);
    }

    [Fact]
    public void ADisguisedCofferIsDrawnAsAChestThatNowAndThenLiftsItsLid()
    {
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(4.5f, 0f, 4.5f),
            enemies: [new EnemyPlacement(EntityKind.GnashingCoffer, new Vec3(7.5f, 0f, 4.5f))]);
        var coffer = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.GnashingCoffer);
        int liftedTick = Enumerable.Range(0, ChestTell.PeriodTicks).First(tick => ChestTell.IsLifted(coffer.Id.Value, tick));

        rig.Builder.Build(0f, Alpha0);
        Assert.Single(rig.Builder.StandingItems, item => item.Frame.Sheet == ChestClosedSheet);

        rig.Builder.Build(liftedTick, Alpha0);
        Assert.Single(rig.Builder.StandingItems, item => item.Frame.Sheet == ChestLiftedSheet);
    }

    // Breaks if the wisp is lit like the others: it takes no slot, so it would be shown as the hero's colours in the dark.
    [Fact]
    public void AnEmberWispShowsItsOwnColours()
    {
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(4.5f, 0f, 4.5f),
            enemies: [new EnemyPlacement(EntityKind.EmberWisp, new Vec3(7.5f, 0f, 4.5f))]);
        var wisp = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.EmberWisp);

        rig.Builder.Build(0f, Alpha0);

        Assert.True(rig.Builder.StandingItems.Single(item => item.IsCharacter && item.EntityId == wisp.Id).SelfLit);
        Assert.False(rig.Builder.StandingItems.Single(item => item.IsCharacter && item.EntityId == rig.Session.World.Hero.Id).SelfLit);
    }

    [Fact]
    public void AnOpenedChestUsesTheOpenChestFrame()
    {
        var hero = new Vec3(4.5f, 0f, 4.5f);
        var rig = Make(OpenRows(TestWorlds.RoomSize), hero, chests: [new Vec3(5.5f, 0f, 4.5f)]);
        var chest = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Chest);
        rig.Session.World.Submit(new OpenChest(chest.Id));
        for (int i = 0; i < MaxTicksToOpen && !chest.IsOpened; i++) rig.Session.World.Tick();
        Assert.True(chest.IsOpened, "the hero must have opened the chest for this test to mean anything");

        rig.Builder.Build(0f, Alpha0);

        Assert.Contains(rig.Builder.StandingItems, item => item.Frame.Sheet == ChestOpenSheet);
        Assert.DoesNotContain(rig.Builder.StandingItems, item => item.Frame.Sheet == ChestClosedSheet);
    }

    [Fact]
    public void EachChestIsDrawnInItsOwnOpenOrClosedFrame()
    {
        var hero = new Vec3(4.5f, 0f, 4.5f);
        var rig = Make(OpenRows(TestWorlds.RoomSize), hero, chests: [new Vec3(5.5f, 0f, 4.5f), new Vec3(6.5f, 0f, 6.5f)]);
        var first = rig.Session.World.Entities.First(entity => entity.Kind == EntityKind.Chest);
        rig.Session.World.Submit(new OpenChest(first.Id));
        for (int i = 0; i < MaxTicksToOpen && !first.IsOpened; i++) rig.Session.World.Tick();

        rig.Builder.Build(0f, Alpha0);

        Assert.Single(rig.Builder.StandingItems, item => item.Frame.Sheet == ChestOpenSheet);
        Assert.Single(rig.Builder.StandingItems, item => item.Frame.Sheet == ChestClosedSheet);
    }

    // Breaks if the item on the floor is not drawn, or is lit like the room and lost in a dark corner.
    [Fact]
    public void AnItemOnTheFloorIsDrawnInItsOwnColours()
    {
        var hero = new Vec3(4.5f, 0f, 4.5f);
        var rig = Make(OpenRows(TestWorlds.RoomSize), hero, chests: [new Vec3(5.5f, 0f, 4.5f)]);
        var chest = rig.Session.World.Entities.Single(entity => entity.Kind == EntityKind.Chest);
        rig.Session.World.Submit(new OpenChest(chest.Id));
        for (int i = 0; i < MaxTicksToOpen && !chest.IsOpened; i++) rig.Session.World.Tick();

        rig.Builder.Build(0f, Alpha0);

        Assert.Single(rig.Builder.StandingItems, item => item.Frame.Sheet == PotionSheet && item.SelfLit);
    }

    [Fact]
    public void AMovingHeroIsDrawnBetweenHisLastAndHisCurrentPosition()
    {
        var rig = Make(OpenRows(TestWorlds.RoomSize), new Vec3(4.5f, 0f, 4.5f), smooth: true);
        rig.Session.Step(() => rig.Session.World.Submit(new MoveTo(new Vec3(8.5f, 0f, 4.5f))));
        rig.Camera.Place(4.5f, 4.5f, false);

        rig.Builder.Build(0f, Alpha0);
        int atStart = rig.Builder.StandingItems.Single(item => item.IsCharacter).TopLeft.X;
        rig.Builder.Build(0f, Alpha1);
        int atEnd = rig.Builder.StandingItems.Single(item => item.IsCharacter).TopLeft.X;

        Assert.True(atEnd > atStart, "at alpha 1 the hero is drawn at his current, further position");
    }

    [Fact]
    public void BuildingAgainReplacesTheListsInsteadOfAppending()
    {
        var rig = Make(RowsWithWalls(TestWorlds.RoomSize, (7, 7)), new Vec3(6.5f, 0f, 6.5f));
        rig.Builder.Build(0f, Alpha0);
        int floors = rig.Builder.FloorItems.Count;
        int standing = rig.Builder.StandingItems.Count;

        rig.Builder.Build(0f, Alpha0);

        Assert.Equal((floors, standing), (rig.Builder.FloorItems.Count, rig.Builder.StandingItems.Count));
    }
}
