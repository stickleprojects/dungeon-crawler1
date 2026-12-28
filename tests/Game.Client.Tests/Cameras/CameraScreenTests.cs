using Xunit;
using Xunit.Abstractions;
using Game.Client.Cameras;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Cameras;

/// <summary><see cref="Camera.ScreenToWorld"/> and <see cref="Camera.WorldToScreen"/>.</summary>
public class CameraScreenTests(ITestOutputHelper output)
{
    const int RoomSize = 12, RoomMargin = 2;
    const int ScreenWidth = 2340, ScreenHeight = 1080;
    const float MaxWallHeight = 4f, WallHeight = 3f;
    const int WallX = 5, WallZ = 5;
    const float PixelTolerance = 0.1f; // world units: more than half a target pixel at this zoom

    readonly AnyInput _any = new(output);

    static Camera PlacedCamera()
    {
        var camera = new Camera();
        camera.Configure(14f, 390, 176, 6, 1);
        camera.Place(WallX, WallZ, subpixel: true);
        return camera;
    }

    static float NoWalls(int x, int z) => 0f;
    static float OneWall(int x, int z) => x == WallX && z == WallZ ? WallHeight : 0f;

    static (float X, float Z, bool Wall) Touch(Camera camera, (float X, float Y) screen, System.Func<int, int, float> heightAt) =>
        camera.ScreenToWorld(screen.X, screen.Y, ScreenWidth, ScreenHeight, heightAt, MaxWallHeight);

    static (float X, float Z, bool Wall) TouchAt(Camera camera, float wx, float y, float wz) =>
        Touch(camera, camera.WorldToScreen(wx, y, wz, ScreenWidth, ScreenHeight), OneWall);

    [Fact]
    public void Touching_where_a_floor_point_is_shown_gives_that_point()
    {
        var camera = PlacedCamera();
        var point = _any.AnyFloorPosition(RoomSize, RoomMargin);
        var touched = Touch(camera, camera.WorldToScreen(point.X, 0f, point.Z, ScreenWidth, ScreenHeight), NoWalls);
        Assert.False(touched.Wall);
        Assert.Equal(point.X, touched.X, PixelTolerance);
        Assert.Equal(point.Z, touched.Z, PixelTolerance);
    }

    [Fact]
    public void Touching_a_wall_face_picks_the_wall_tile()
    {
        var touched = TouchAt(PlacedCamera(), WallX + 0.5f, WallHeight / 2, WallZ + 0.5f);
        Assert.True(touched.Wall);
        Assert.Equal((WallX, WallZ), ((int)touched.X, (int)touched.Z));
    }

    [Fact]
    public void Floor_hidden_behind_a_wall_picks_the_wall()
    {
        Assert.True(TouchAt(PlacedCamera(), WallX - 0.5f, 0f, WallZ - 0.5f).Wall);
    }

    [Fact]
    public void Floor_in_front_of_a_wall_is_still_floor()
    {
        Assert.False(TouchAt(PlacedCamera(), WallX + 1.5f, 0f, WallZ + 1.5f).Wall);
    }
}
