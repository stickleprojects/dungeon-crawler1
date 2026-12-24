using Game.Core;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests;

/// <summary><see cref="Camera.Follow"/>: which point of the world the settings make the camera hold.</summary>
public class CameraFollowWorldTests(ITestOutputHelper output)
{
    const float FrameSeconds = 1f / 60f;
    const float BansheeDistanceUnits = 2f;
    const float RenderShiftUnits = 0.75f; // the fake render position differs from the tick position by this much

    readonly AnyInput _any = new(output);

    World AnyWorldWithBanshee()
    {
        var hero = _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);
        return TestWorlds.OpenRoom(hero, _any.AnyWorldSeed(), new[] { new Vec3(hero.X + BansheeDistanceUnits, 0f, hero.Z) });
    }

    static Vec3 Shifted(Entity entity) => new(entity.Pos.X + RenderShiftUnits, entity.Pos.Y, entity.Pos.Z);

    static (float, float) Origin(Camera camera) => (camera.ExactOx, camera.ExactOy);

    static (float, float) OriginWhenPlacedAt(float x, float z)
    {
        var camera = new Camera();
        camera.Place(x, z, subpixel: false);
        return Origin(camera);
    }

    [Fact]
    public void Smooth_camera_holds_the_hero_where_he_is_drawn()
    {
        var world = AnyWorldWithBanshee();
        var camera = new Camera(new CameraSettings(Smooth: true));
        camera.Follow(world.Hero, world.Entities, Shifted, FrameSeconds);
        var drawn = Shifted(world.Hero);
        Assert.Equal(OriginWhenPlacedAt(drawn.X, drawn.Z), Origin(camera));
    }

    [Fact]
    public void Legacy_camera_holds_the_midpoint_of_the_tick_positions()
    {
        var world = AnyWorldWithBanshee();
        var camera = new Camera();
        camera.Follow(world.Hero, world.Entities, Shifted, FrameSeconds);
        var focus = CameraFollow.LegacyFocus(world.Hero.Pos, world.Entities, null);
        Assert.Equal(OriginWhenPlacedAt(focus.X, focus.Z), Origin(camera));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Focus_override_wins_over_following(bool smooth)
    {
        var world = AnyWorldWithBanshee();
        var focus = (X: _any.AnyFloat(), Z: _any.AnyFloat());
        var camera = new Camera(new CameraSettings(Smooth: smooth, FocusOverride: focus));
        camera.Follow(world.Hero, world.Entities, Shifted, FrameSeconds);
        Assert.Equal(OriginWhenPlacedAt(focus.X, focus.Z), Origin(camera));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Picture_is_not_shifted_without_both_smooth_and_subpixel(bool smooth, bool subpixel)
    {
        var world = AnyWorldWithBanshee();
        var camera = new Camera(new CameraSettings(Smooth: smooth, Subpixel: subpixel));
        camera.Follow(world.Hero, world.Entities, Shifted, FrameSeconds);
        Assert.Equal((0, 0), (camera.ShiftX, camera.ShiftY));
    }
}
