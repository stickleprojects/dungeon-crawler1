using System.Linq;
using Game.Core;
using Game.Core.Entities;
using Game.Client.Cameras;
using Game.Client.Input;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Scene;
using Game.Client.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Input;

public class HitBoxBuilderTests
{
    const float TestPpu = 14f;
    const int InternalWidth = 192;
    const int InternalHeight = 128;
    const int Scale = 4;
    const float ApartUnits = 2f;

    readonly AnyInput _any;
    readonly Vec3 _hero;
    readonly Camera _camera = new();

    public HitBoxBuilderTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        _camera.Configure(TestPpu, InternalWidth, InternalHeight, Scale, 0);
        _camera.Place(_hero.X, _hero.Z, false);
    }

    (WorldSession Session, HitBoxBuilder Builder) Make(Vec3[]? banshees = null, Vec3[]? chests = null)
    {
        ulong seed = _any.AnyWorldSeed();
        var session = new WorldSession(() => TestWorlds.OpenRoom(_hero, seed, banshees, chests), smooth: false, _ => { }, eventLog: null);
        return (session, new HitBoxBuilder(session, _camera, () => 0f));
    }

    static HitBox BoxOf(HitBoxBuilder builder, PickKind kind) => Assert.Single(builder.Boxes, box => box.Kind == kind);

    // Breaks if an enemy's box is not as big as its look says, or does not stand on the point the camera draws its feet at.
    [Fact]
    public void AnEnemysBoxStandsOnItsFeetWithTheSizeOfItsLook()
    {
        var (session, builder) = Make(banshees: [new Vec3(_hero.X + ApartUnits, 0f, _hero.Z)]);
        var banshee = session.World.Entities.Single(entity => entity.IsEnemy);
        var look = CharacterLooks.Of(banshee.Kind);

        builder.Build();

        var box = BoxOf(builder, PickKind.Enemy);
        var feet = _camera.ProjI(banshee.Pos.X, banshee.Pos.Y, banshee.Pos.Z);
        Assert.Equal(banshee.Id, box.Id);
        Assert.Equal(look.BodyWidthUnits * TestPpu, box.W);
        Assert.Equal(look.BodyHeightPx(TestPpu), box.H);
        Assert.Equal(feet.X, box.X + box.W / 2f, 0.001f);
        Assert.Equal(feet.Y, box.Y + box.H, 0.001f);
    }

    // Breaks if a closed chest cannot be tapped, or its box is an enemy's.
    [Fact]
    public void AClosedChestHasAChestBox()
    {
        var (session, builder) = Make(chests: [new Vec3(_hero.X + ApartUnits, 0f, _hero.Z)]);

        builder.Build();

        var box = BoxOf(builder, PickKind.Chest);
        Assert.Equal(session.World.Entities.Single(entity => entity.Kind == EntityKind.Chest).Id, box.Id);
        Assert.Equal(ChestShape.WidthUnits * TestPpu, box.W);
    }

    // Breaks if the hero gets a box, so that a tap on him is taken for a target.
    [Fact]
    public void TheHeroHasNoBox()
    {
        var (_, builder) = Make();

        builder.Build();

        Assert.Empty(builder.Boxes);
    }

    // Breaks if the boxes of earlier frames are kept, so that a tap finds things where they no longer are.
    [Fact]
    public void BuildingAgainReplacesTheBoxes()
    {
        var (_, builder) = Make(chests: [new Vec3(_hero.X + ApartUnits, 0f, _hero.Z)]);

        builder.Build();
        builder.Build();

        Assert.Single(builder.Boxes);
    }
}
